using System;
using System.IO;
using System.Text.Json;

namespace Haden.HardwareSmoke
{
    public sealed class ScanRangeCalibration
    {
        public int LeftMotorCount { get; set; }
        public int RightMotorCount { get; set; }
        public int MotorPort { get; set; }
        public DateTime RecordedUtc { get; set; }

        public int Travel => checked(RightMotorCount - LeftMotorCount);
        public double Midpoint => ((double)LeftMotorCount + RightMotorCount) / 2;

        public void Validate()
        {
            if (MotorPort < 0 || MotorPort > 2 || (long)RightMotorCount - LeftMotorCount < 20 ||
                (long)RightMotorCount - LeftMotorCount > 4000)
                throw new InvalidDataException("Invalid scan calibration: check the motor port and confirmed endpoint counts.");
        }

        public void Save(string path)
        {
            Validate();
            string fullPath = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            string temp = fullPath + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(temp, fullPath, true);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        public static ScanRangeCalibration Load(string path)
        {
            var value = JsonSerializer.Deserialize<ScanRangeCalibration>(File.ReadAllText(path))
                ?? throw new InvalidDataException("Empty scan calibration.");
            value.Validate();
            return value;
        }
    }

    public static class ScanPulseAssessment
    {
        public static string Problem(int before, int after, int direction, int requestedDegrees)
        {
            long delta = (long)after - before;
            if (direction != -1 && direction != 1) throw new ArgumentOutOfRangeException(nameof(direction));
            if (requestedDegrees <= 0) throw new ArgumentOutOfRangeException(nameof(requestedDegrees));
            if (Math.Abs(delta) < 3) return "No measurable movement; this does not establish a mechanical stop.";
            if (Math.Sign(delta) != direction) return "Movement was opposite the requested direction.";
            if (Math.Abs(delta) > requestedDegrees + 10L) return "Movement exceeded the requested limit and tolerance.";
            return null;
        }
    }
}
