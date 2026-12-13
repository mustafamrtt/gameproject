using System;

namespace TcpAiClient
{
    [Serializable]
    public class ObservationPacket
    {
        public int agent_id;
        public float[] obs;
        public float reward;
        public bool done;
    }

    [Serializable]
    public class BatchObservationPacket
    {
        public ObservationPacket[] agents;
    }

    [Serializable]
    public class ActionPacket
    {
        public float[] action;
    }

    [Serializable]
    public class BatchActionPacket
    {
        public ActionPacket[] actions;
    }
}