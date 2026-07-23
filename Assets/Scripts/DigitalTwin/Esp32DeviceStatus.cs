using System;

namespace VRCooked.DigitalTwin
{
    /// <summary>
    /// Mirrors the JSON payload returned by GET /status on the ESP32.
    /// </summary>
    [Serializable]
    public class Esp32DeviceStatus
    {
        public int hall;
        public int bed1;
        public int bed2;
        public int fan1;
        public int fan2;

        public int GetState(Esp32DeviceId deviceId)
        {
            switch (deviceId)
            {
                case Esp32DeviceId.Hall: return hall;
                case Esp32DeviceId.Bed1: return bed1;
                case Esp32DeviceId.Bed2: return bed2;
                case Esp32DeviceId.Fan1: return fan1;
                case Esp32DeviceId.Fan2: return fan2;
                default: return 0;
            }
        }
    }

    public enum Esp32DeviceId
    {
        Hall,
        Bed1,
        Bed2,
        Fan1,
        Fan2
    }

    public static class Esp32DeviceIdExtensions
    {
        public static string ToApiName(this Esp32DeviceId deviceId)
        {
            switch (deviceId)
            {
                case Esp32DeviceId.Hall: return "hall";
                case Esp32DeviceId.Bed1: return "bed1";
                case Esp32DeviceId.Bed2: return "bed2";
                case Esp32DeviceId.Fan1: return "fan1";
                case Esp32DeviceId.Fan2: return "fan2";
                default: return string.Empty;
            }
        }
    }
}
