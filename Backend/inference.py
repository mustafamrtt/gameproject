import json
import os
import torch
from dqn import DQN

n_observations = 20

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

BRAKE_ACTION_INDICES = tuple(i for i, a in enumerate(ACTIONS) if a[1] <= 0.0)
_SKILL_OBS_BY_ID = {1: 13, 2: 14, 3: 15}
SKILL_ACTION_OBS_MAP = tuple(
    (i, _SKILL_OBS_BY_ID[a[2]]) for i, a in enumerate(ACTIONS) if a[2] in _SKILL_OBS_BY_ID
)


policy_net = DQN(n_observations, n_actions)
checkpoint = None

policy_net.eval()


def build_action_mask(states):
    mask = torch.ones((states.shape[0], n_actions), dtype=torch.bool, device=states.device)
    moving_forward = states[:, 7] > 0.12
    for brake_idx in BRAKE_ACTION_INDICES:
        mask[:, brake_idx] = moving_forward
    for action_idx, obs_idx in SKILL_ACTION_OBS_MAP:
        mask[:, action_idx] = states[:, obs_idx] > 0.5
    return mask


def select_model(model):
    if model == "untrained":
        if os.path.exists("untrained.pth"):
            checkpoint = torch.load("untrained.pth", weights_only=True)
            policy_net.load_state_dict(checkpoint)
            print("untrained.pth is ready", flush=True)
        else:
            print("Untrained model (rastgele ağırlıklar) ile başlatılıyor.", flush=True)
    elif model == "trained":
        if os.path.exists("trained.pth"):
            checkpoint = torch.load("trained.pth", weights_only=True)
            policy_net.load_state_dict(checkpoint)
            print("trained.pth is ready", flush=True)
        else:
            print("Uyarı: trained.pth bulunamadı, untrained olarak devam ediliyor.", flush=True)
    else:
        raise ValueError(f"Unvalid model: {model}")

    policy_net.eval()


def predict_action(message):
    if not message:
        return None

    data = json.loads(message)
    agents = data.get("agents", [])
    if not agents:
        return (json.dumps({"actions": []}) + "\n").encode("utf-8")

    obs_list = [agent["obs"] for agent in agents]
    state_tensor = torch.tensor(obs_list, dtype=torch.float32)

    with torch.no_grad():
        valid_mask = build_action_mask(state_tensor)
        q_values = policy_net(state_tensor).masked_fill(~valid_mask, -1e9)
        action_ids = q_values.argmax(1).tolist()

    return (
        json.dumps({"actions": [{"action": ACTIONS[aid]} for aid in action_ids]}) + "\n"
    ).encode("utf-8")