
from collections import deque
import random

class ReplayMemory():

    def __init__(self,maxlen,seed=None):
        self.memory = deque([],maxlen=maxlen)


        if seed is not None:
            random.seed(seed)

    def push(self,obs,action_id,reward,next_obs,done):
        self.memory.append((obs,action_id,reward,next_obs,done))

    def sample(self, sample_size):
        return random.sample(self.memory,sample_size)

    def __len__(self):
        return len(self.memory)