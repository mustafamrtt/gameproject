import os
from torch import optim,nn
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
EPS_DECAY = 2500
TAU = 0.005
LR = 3e-4

n_actions = 7



n_observations = 13

policy_net = DQN(n_observations,n_actions)
target_net = DQN(n_observations,n_actions)


target_net.load_state_dict(policy_net.state_dict())
target_net.eval()

optimizer = optim.AdamW(policy_net.parameters(),lr=LR,amsgrad=True)
memory  = ReplayMemory(10000)
steps_done = 0

def select_model(model_type):
    if model_type == "trained":
        if os.path.exists("trained.pth"):
            policy_net.load_state_dict(torch.load("trained.pth", weights_only=True))
            target_net.load_state_dict(policy_net.state_dict())
            target_net.eval()
            print("trained.pth is ready")
        else:
            print("Uyarı: trained.pth bulunamadı, untrained olarak devam ediliyor.")
    else:
        print("Untrained model ile başlatılıyor.")



def select_action(state):
    global steps_done
    sample = random.random()
    eps_threshold = EPS_END + (EPS_START - EPS_END)* \
        math.exp(-1. *steps_done / EPS_DECAY)
    steps_done+= 1
    if sample > eps_threshold:
        with torch.no_grad():
            return policy_net(state).max(1).indices.view(1,1)
    else:
       return torch.tensor([[random.randrange(n_actions)]], dtype=torch.long)

episode_duration = []

def optimize_model():
    if len(memory) < BATCH_SIZE:
        return
    transition = memory.sample(BATCH_SIZE)
    
    obs_batch, action_batch, reward_batch, next_obs_batch, done_batch = zip(*transition)

    state_batch = torch.tensor(obs_batch, dtype=torch.float32)               # [BATCH_SIZE, 12]
    action_batch = torch.tensor(action_batch, dtype=torch.long).unsqueeze(1) # [BATCH_SIZE, 1] -> gather() için
    reward_batch = torch.tensor(reward_batch, dtype=torch.float32)           # [BATCH_SIZE]
    next_state_batch = torch.tensor(next_obs_batch, dtype=torch.float32)     # [BATCH_SIZE, 12]
    done_batch = torch.tensor(done_batch, dtype=torch.float32)               # [BATCH_SIZE] (True->1.0, False->0.0)

    state_action_values = policy_net(state_batch).gather(1,action_batch)

    with torch.no_grad():
        next_state_values = target_net(next_state_batch).max(1).values

    expected_state_action_values  = reward_batch + (GAMMA * next_state_values * (1.0 - done_batch))

    criterion = nn.SmoothL1Loss()

    loss = criterion(state_action_values,expected_state_action_values.unsqueeze(1))

    optimizer.zero_grad()

    loss.backward()

    torch.nn.utils.clip_grad_value_(policy_net.parameters(),100)

    optimizer.step()

    if(steps_done>0 and steps_done % 1000 == 0):
        torch.save(policy_net.state_dict(),"trained.pth")


ACTIONS = [
    [0.0,1.0],
    [-1.0,1.0],
    [1.0,1.0],
    [0.0,-1.0],
    [0.0,0.0],
    [-1.0,0.0],
    [1.0,0.0]
]

prev_obs = None
prev_action_id = None


def train_model(message):

    global prev_obs,prev_action_id

    if not message:
        return

    data = json.loads(message)
    obs = data["obs"]
    reward = float(data["reward"])
    done = bool(data["done"])
    if prev_obs is not None:
        memory.push(prev_obs, prev_action_id, reward, obs, done)

        # 2. Yeterli veri varsa 1 adım eğit
        optimize_model()

        # 3. Target network'ü yumuşak güncelle (TAU)
        target_net_state_dict = target_net.state_dict()
        policy_net_state_dict = policy_net.state_dict()
        for key in policy_net_state_dict:
            target_net_state_dict[key] = (
                policy_net_state_dict[key] * TAU
                + target_net_state_dict[key] * (1 - TAU)
            )
        target_net.load_state_dict(target_net_state_dict)

    # 4. Yeni gözlem için aksiyon seç
    state_tensor = torch.tensor(obs, dtype=torch.float32).unsqueeze(0)
    action_id = select_action(state_tensor).item()

    # 5. Bölüm bittiyse (done) önceki adımı sıfırla ki yeni bölümle karışmasın
    if done:
        prev_obs = None
        prev_action_id = None
    else:
        prev_obs = obs
        prev_action_id = action_id

    # 6. Seçilen action_id'yi [steer, accel] olarak Unity'ye gönder
    return (json.dumps({"action": ACTIONS[action_id]}) + "\n").encode("utf-8")
    


