import os
from torch import optim, nn
import torch
from dqn import DQN
from experience import ReplayMemory
import random
import math
import json
import time

_log_start_time = time.time()
_log_physics_steps = 0


BATCH_SIZE = 128
MIN_REPLAY_SIZE = 4096
GAMMA = 0.99
EPS_START = 0.9
EPS_END = 0.02
EPS_DECAY = 75000
RESET_EPS_ON_LOAD = True
TARGET_EPS_ON_LOAD = 0.25
TAU = 0.005
LR = 3e-4
UPDATES_PER_STEP = 1

MODEL_PATH = "trained.pth"
CHECKPOINT_PATH = "checkpoint.pth"

ACTIONS = [
    [0.0, 1.0, 0],    # Düz gaz
    [-1.0, 1.0, 0],   # Sol + gaz
    [1.0, 1.0, 0],    # Sağ + gaz
    [0.0, -1.0, 0],   # Düz fren
    [-1.0, 0.0, 0],   # Sol + gazsız
    [1.0, 0.0, 0],    # Sağ + gazsız
    [-1.0, -1.0, 0],  # Sol + fren
    [1.0, -1.0, 0],   # Sağ + fren
    [0.0, 1.0, 1],    # Laser
    [0.0, 1.0, 2],    # Bomb
    [0.0, 1.0, 3],    # Oil
]

n_actions = len(ACTIONS)
n_observations = 20

# Fren ve skill aksiyon indeksleri ACTIONS'tan dinamik türetilir
BRAKE_ACTION_INDICES = tuple(i for i, a in enumerate(ACTIONS) if a[1] < 0.0)
_SKILL_OBS_BY_ID = {1: 13, 2: 14, 3: 15}
SKILL_ACTION_OBS_MAP = tuple(
    (i, _SKILL_OBS_BY_ID[a[2]]) for i, a in enumerate(ACTIONS) if a[2] in _SKILL_OBS_BY_ID
)

policy_net = DQN(n_observations, n_actions)
target_net = DQN(n_observations, n_actions)

target_net.load_state_dict(policy_net.state_dict())
target_net.eval()

optimizer = optim.AdamW(policy_net.parameters(), lr=LR, amsgrad=True)
memory = ReplayMemory(100000)
steps_done = 0
last_save_step = 0
updates_done = 0
last_loss = 0.0


def save_checkpoint():
    global last_save_step
    torch.save(policy_net.state_dict(), MODEL_PATH)
    torch.save(
        {
            "policy_net": policy_net.state_dict(),
            "optimizer": optimizer.state_dict(),
            "steps_done": steps_done,
        },
        CHECKPOINT_PATH,
    )
    last_save_step = steps_done


def build_action_mask(states):
    """Hazır olmayan skill aksiyonlarını (8, 9, 10) ve araç dururken frenleri (3, 6, 7) maskeler."""
    mask = torch.ones((states.shape[0], n_actions), dtype=torch.bool, device=states.device)
    moving_forward = states[:, 7] > 0.05
    for brake_idx in BRAKE_ACTION_INDICES:
        mask[:, brake_idx] = moving_forward
    for action_idx, obs_idx in SKILL_ACTION_OBS_MAP:
        mask[:, action_idx] = states[:, obs_idx] > 0.5
    return mask


def select_model(model_type):
    global steps_done, last_save_step

    if model_type == "trained":
        if os.path.exists(CHECKPOINT_PATH):
            checkpoint = torch.load(CHECKPOINT_PATH, weights_only=True)
            policy_net.load_state_dict(checkpoint["policy_net"])
            target_net.load_state_dict(policy_net.state_dict())
            target_net.eval()
            optimizer.load_state_dict(checkpoint["optimizer"])
            steps_done = checkpoint.get("steps_done", 0)
            if RESET_EPS_ON_LOAD:
                steps_done = int(-EPS_DECAY * math.log((TARGET_EPS_ON_LOAD - EPS_END) / (EPS_START - EPS_END)))
            last_save_step = steps_done
            current_eps = EPS_END + (EPS_START - EPS_END) * math.exp(-1.0 * steps_done / EPS_DECAY)
            print(
                f"checkpoint.pth yüklendi (steps_done={steps_done}, eps={current_eps:.4f})",
                flush=True,
            )
        elif os.path.exists(MODEL_PATH):
            policy_net.load_state_dict(torch.load(MODEL_PATH, weights_only=True))
            target_net.load_state_dict(policy_net.state_dict())
            target_net.eval()
            print("trained.pth yüklendi (checkpoint.pth yok, steps_done=0)", flush=True)
        else:
            print("Uyarı: checkpoint.pth ve trained.pth bulunamadı, untrained olarak devam ediliyor.", flush=True)
    else:
        print("Untrained model ile başlatılıyor.", flush=True)


def select_actions(obs_list):
    """Tüm ajanlar için tek batch forward pass + geçerli aksiyon maskesi ile epsilon-greedy seçim."""
    global steps_done
    state_tensor = torch.tensor(obs_list, dtype=torch.float32)
    valid_mask = build_action_mask(state_tensor)

    with torch.no_grad():
        q_values = policy_net(state_tensor).masked_fill(~valid_mask, -1e9)
        greedy_actions = q_values.argmax(1).tolist()

    action_ids = []
    for i in range(len(obs_list)):
        eps_threshold = EPS_END + (EPS_START - EPS_END) * math.exp(-1.0 * steps_done / EPS_DECAY)
        steps_done += 1
        if random.random() > eps_threshold:
            action_ids.append(greedy_actions[i])
        else:
            valid_indices = torch.nonzero(valid_mask[i], as_tuple=False).squeeze(1).tolist()
            action_ids.append(random.choice(valid_indices))

    return action_ids


episode_duration = []


def optimize_model():
    if len(memory) < MIN_REPLAY_SIZE:
        return
    transition = memory.sample(BATCH_SIZE)

    obs_batch, action_batch, reward_batch, next_obs_batch, done_batch = zip(*transition)

    state_batch = torch.tensor(obs_batch, dtype=torch.float32)               # [BATCH_SIZE, 20]
    action_batch = torch.tensor(action_batch, dtype=torch.long).unsqueeze(1) # [BATCH_SIZE, 1] -> gather() için
    reward_batch = torch.tensor(reward_batch, dtype=torch.float32)           # [BATCH_SIZE]
    next_state_batch = torch.tensor(next_obs_batch, dtype=torch.float32)     # [BATCH_SIZE, 20]
    done_batch = torch.tensor(done_batch, dtype=torch.float32)               # [BATCH_SIZE] (True->1.0, False->0.0)

    state_action_values = policy_net(state_batch).gather(1, action_batch)

    # Double DQN + sonraki durum için skill aksiyon maskesi
    with torch.no_grad():
        next_valid_mask = build_action_mask(next_state_batch)
        next_q_policy = policy_net(next_state_batch).masked_fill(~next_valid_mask, -1e9)
        next_actions = next_q_policy.argmax(1, keepdim=True)
        next_state_values = target_net(next_state_batch).gather(1, next_actions).squeeze(1)

    expected_state_action_values = reward_batch + (GAMMA * next_state_values * (1.0 - done_batch))

    criterion = nn.SmoothL1Loss()

    loss = criterion(state_action_values, expected_state_action_values.unsqueeze(1))

    optimizer.zero_grad()

    loss.backward()

    torch.nn.utils.clip_grad_value_(policy_net.parameters(), 100)

    optimizer.step()

    global last_save_step, updates_done, last_loss
    updates_done += 1
    last_loss = float(loss.item())

    if steps_done - last_save_step >= 1000:
        save_checkpoint()


prev_obs = {}
prev_action_id = {}


def train_model(message):
    if not message:
        return None

    data = json.loads(message)
    agents = data.get("agents", [])
    if not agents:
        return (json.dumps({"actions": []}) + "\n").encode("utf-8")

    pushed_any = False
    obs_list = [agent["obs"] for agent in agents]

    # 1. Önceki adımları ReplayMemory'ye ekle
    for agent in agents:
        agent_id = agent.get("agent_id", 0)
        obs = agent["obs"]
        reward = float(agent["reward"])
        done = bool(agent["done"])

        if agent_id in prev_obs:
            memory.push(prev_obs[agent_id], prev_action_id[agent_id], reward, obs, done)
            pushed_any = True

    # 2. En az bir geçiş eklendiyse eğit ve target_net'i yerinde (in-place) yumuşak güncelle (TAU)
    if pushed_any:
        for _ in range(UPDATES_PER_STEP):
            optimize_model()

            with torch.no_grad():
                for target_p, policy_p in zip(target_net.parameters(), policy_net.parameters()):
                    target_p.lerp_(policy_p, TAU)

    # 3. Tüm ajanlar için tek batch forward pass ile aksiyon seç
    action_ids = select_actions(obs_list)

    # 4. Bölüm bittiyse (done) sadece o ajanın önceki adımını sil, değilse güncelle
    for agent, action_id in zip(agents, action_ids):
        agent_id = agent.get("agent_id", 0)
        if bool(agent["done"]):
            prev_obs.pop(agent_id, None)
            prev_action_id.pop(agent_id, None)
        else:
            prev_obs[agent_id] = agent["obs"]
            prev_action_id[agent_id] = action_id

    global _log_start_time, _log_physics_steps
    _log_physics_steps += 1
    now = time.time()
    elapsed = now - _log_start_time

    if elapsed >= 5.0:
        steps_per_sec = _log_physics_steps / elapsed
        eps = EPS_END + (EPS_START - EPS_END) * math.exp(-1.0 * steps_done / EPS_DECAY)
        print(
            f"[Train] {steps_per_sec:.1f} adım/sn | steps_done={steps_done} | eps={eps:.3f} | mem={len(memory)}",
            flush=True,
        )
        _log_start_time = now
        _log_physics_steps = 0

    # 5. Tüm ajanların aksiyonlarını tek pakette Unity'ye gönder
    return (
        json.dumps({"actions": [{"action": ACTIONS[aid]} for aid in action_ids]}) + "\n"
    ).encode("utf-8")