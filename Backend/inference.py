import json
import torch
from dqn import DQN

n_observations = 13
n_actions = 7

ACTIONS = [
    [0.0, 1.0],
    [-1.0, 1.0],
    [1.0, 1.0],
    [0.0, -1.0],
    [0.0, 0.0],
    [-1.0, 0.0],
    [1.0, 0.0],
]


policy_net = DQN(n_observations, n_actions)
checkpoint = None

policy_net.eval()

def select_model(model):
    if model == "untrained":
        checkpoint = torch.load("untrained.pth", weights_only=True)
    elif model == "trained":
        checkpoint = torch.load("trained.pth", weights_only=True)
    else:
        raise ValueError(f"Geçersiz model: {model}")

   
    policy_net.load_state_dict(checkpoint)
    policy_net.eval()


def predict_action(message):
    if not message:
        return None

    data = json.loads(message)
    obs = data["obs"]

    state_tensor = torch.tensor(obs, dtype=torch.float32).unsqueeze(0)

    with torch.no_grad():
        action_id = policy_net(state_tensor).max(1).indices.item()

    return (json.dumps({"action": ACTIONS[action_id]}) + "\n").encode("utf-8")