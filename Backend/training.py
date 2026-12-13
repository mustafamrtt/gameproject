import os
from torch import optim, nn
import torch
from dqn import DQN
from experience import ReplayMemory
import random
import math
import json


BATCH_SIZE = 128
GAMMA = 0.99
EPS_START = 0.9
EPS_END = 0.01
EPS_DECAY = 50000
TAU = 0.005
LR = 3e-4

MODEL_PATH = "trained.pth"
CHECKPOINT_PATH = "checkpoint.pth"

n_actions = 10
n_observations = 16

policy_net = DQN(n_observations, n_actions)
target_net = DQN(n_observations, n_actions)

target_net.load_state_dict(policy_net.state_dict())
target_net.eval()

optimizer = optim.AdamW(policy_net.parameters(), lr=LR, amsgrad=True)
memory = ReplayMemory(10000)
steps_done = 0
last_save_step = 0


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
            last_save_step = steps_done
            print(f"checkpoint.pth yüklendi (steps_done={steps_done})", flush=True)
        elif os.path.exists(MODEL_PATH):
            policy_net.load_state_dict(torch.load(MODEL_PATH, weights_only=True))
            target_net.load_state_dict(policy_net.state_dict())
            target_net.eval()
            print("trained.pth yüklendi (checkpoint.pth yok, steps_done=0)", flush=True)
        else:
            print("Uyarı: checkpoint.pth ve trained.pth bulunamadı, untrained olarak devam ediliyor.", flush=True)
    else:
        print("Untrained model ile başlatılıyor.", flush=True)


def select_action(state):
    global steps_done
    sample = random.random()
    eps_threshold = EPS_END + (EPS_START - EPS_END) * \
        math.exp(-1. * steps_done / EPS_DECAY)
    steps_done += 1
    if sample > eps_threshold:
        with torch.no_grad():
            return policy_net(state).max(1).indices.view(1, 1)
    else:
        return torch.tensor([[random.randrange(n_actions)]], dtype=torch.long)


episode_duration = []


def optimize_model():
    if len(memory) < BATCH_SIZE:
        return
    transition = memory.sample(BATCH_SIZE)

    obs_batch, action_batch, reward_batch, next_obs_batch, done_batch = zip(*transition)

    state_batch = torch.tensor(obs_batch, dtype=torch.float32)               # [BATCH_SIZE, 16]
    action_batch = torch.tensor(action_batch, dtype=torch.long).unsqueeze(1) # [BATCH_SIZE, 1] -> gather() için
    reward_batch = torch.tensor(reward_batch, dtype=torch.float32)           # [BATCH_SIZE]
    next_state_batch = torch.tensor(next_obs_batch, dtype=torch.float32)     # [BATCH_SIZE, 16]
    done_batch = torch.tensor(done_batch, dtype=torch.float32)               # [BATCH_SIZE] (True->1.0, False->0.0)

    state_action_values = policy_net(state_batch).gather(1, action_batch)

    with torch.no_grad():
        next_state_values = target_net(next_state_batch).max(1).values

    expected_state_action_values = reward_batch + (GAMMA * next_state_values * (1.0 - done_batch))

    criterion = nn.SmoothL1Loss()

    loss = criterion(state_action_values, expected_state_action_values.unsqueeze(1))

    optimizer.zero_grad()

    loss.backward()

    torch.nn.utils.clip_grad_value_(policy_net.parameters(), 100)

    optimizer.step()

    global last_save_step
    if steps_done - last_save_step >= 1002:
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


ACTIONS = [
    [0.0, 1.0, 0],
    [-1.0, 1.0, 0],
    [1.0, 1.0, 0],
    [0.0, -1.0, 0],
    [0.0, 0.0, 0],
    [-1.0, 0.0, 0],
    [1.0, 0.0, 0],
    [0.0, 1.0, 1],
    [0.0, 1.0, 2],
    [0.0, 1.0, 3],
]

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
    action_ids = []

    for agent in agents:
        agent_id = agent.get("agent_id", 0)
        obs = agent["obs"]
        reward = float(agent["reward"])
        done = bool(agent["done"])

        # 1. Önceki adım varsa ReplayMemory'ye ekle
        if agent_id in prev_obs:
            memory.push(prev_obs[agent_id], prev_action_id[agent_id], reward, obs, done)
            pushed_any = True

        # 2. Yeni gözlem için aksiyon seç
        state_tensor = torch.tensor(obs, dtype=torch.float32).unsqueeze(0)
        action_id = select_action(state_tensor).item()
        action_ids.append(action_id)

        # 3. Bölüm bittiyse (done) sadece bu ajanın önceki adımını sil
        if done:
            prev_obs.pop(agent_id, None)
            prev_action_id.pop(agent_id, None)
        else:
            prev_obs[agent_id] = obs
            prev_action_id[agent_id] = action_id

    # 4. En az bir geçiş eklendiyse adım başına 1 kez eğit ve target_net'i yumuşak güncelle (TAU)
    if pushed_any:
        optimize_model()

        target_net_state_dict = target_net.state_dict()
        policy_net_state_dict = policy_net.state_dict()
        for key in policy_net_state_dict:
            target_net_state_dict[key] = (
                policy_net_state_dict[key] * TAU
                + target_net_state_dict[key] * (1 - TAU)
            )
        target_net.load_state_dict(target_net_state_dict)

    # 5. Tüm ajanların aksiyonlarını tek pakette Unity'ye gönder
    return (
        json.dumps({"actions": [{"action": ACTIONS[aid]} for aid in action_ids]}) + "\n"
    ).encode("utf-8")