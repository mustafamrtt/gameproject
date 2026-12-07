import torch 
from torch import nn
import torch.nn.functional as F

class DQN(nn.Module):


    def __init__(self,n_observations, n_actions):
        super(DQN, self).__init__()
        self.layer1 = nn.Linear(n_observations,128)
        self.layer2 = nn.Linear(128,128)
        self.layer3 = nn.Linear(128,n_actions)

    def forward(self, x):
        x = F.relu(self.layer1(x))
        x = F.relu(self.layer2(x))
        return self.layer3(x)


if __name__ == "__main__":
    state_dim = 12
    action_dim = 7
    net = DQN(state_dim,action_dim)
    state = torch.randn(1,state_dim)
    output = net(state)
    print(output)

        