using System;

namespace TcpAiClient
{
    [Serializable]
    public class ObservationPacket
    {
        public float[] obs;
        public float reward;
        public bool done;
    }
    [Serializable]
    public class ActionPacket
    {
        public float[] action;
    }
}