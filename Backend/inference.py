import json
import os
import torch
from dqn import DQN

n_observations = 16
n_actions = 10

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


policy_net = DQN(n_observations, n_actions)
checkpoint = None

policy_net.eval()

def select_model(model):
    if model == "untrained":
        if os.path.exists("untrained.pth"):
            checkpoint = torch.load("untrained.pth", weights_only=True)
            policy_net.load_state_dict(checkpoint)
            print("untrained.pth is ready")
        else:
            print("Untrained model (rastgele ağırlıklar) ile başlatılıyor.")
    elif model == "trained":
        if os.path.exists("trained.pth"):
            checkpoint = torch.load("trained.pth", weights_only=True)
            policy_net.load_state_dict(checkpoint)
            print("trained.pth is ready")
        else:
            print("Uyarı: trained.pth bulunamadı, untrained olarak devam ediliyor.")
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
        action_ids = policy_net(state_tensor).max(1).indices.tolist()

    return (
        json.dumps({"actions": [{"action": ACTIONS[aid]} for aid in action_ids]}) + "\n"
    ).encode("utf-8")