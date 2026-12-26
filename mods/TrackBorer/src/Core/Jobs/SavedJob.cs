using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TrackBorer.Core.Jobs;

/// <summary>
/// What a savegame has to know about a job. It contains where the new track will end instead of how much is left, because the
/// game writes the savegame while the train continues: then the remaining number could belong to another moment than the track.
/// </summary>
internal readonly struct SavedJob(ulong vehicleId, double x, double y, double z, bool isRunning, bool isGoingToStation = false)
{
    /// <summary>In front of every text, so that a later version can use another format.</summary>
    private const string Version = "1";

    private const char BetweenJobs = '|';
    private const char BetweenValues = ';';
    private const double Tolerance = 0.5;

    public readonly ulong VehicleId = vehicleId;
    public readonly double X = x;
    public readonly double Y = y;
    public readonly double Z = z;

    /// <summary>False if the train had stopped, and the player can let it continue.</summary>
    public readonly bool IsRunning = isRunning;

    /// <summary>The train drives backwards. Without the mod in control, it would not stop.</summary>
    public readonly bool IsGoingToStation = isGoingToStation;

    public static string Write(IEnumerable<SavedJob> jobs)
    {
        string[] texts = [.. jobs.Select(job => string.Join(
            BetweenValues.ToString(), job.VehicleId, Write(job.X), Write(job.Y), Write(job.Z),
            job.IsGoingToStation ? 2 : job.IsRunning ? 1 : 0))];
        return texts.Length == 0 ? "" : Version + BetweenJobs + string.Join(BetweenJobs.ToString(), texts);
    }

    /// <summary>Leaves out what it does not understand.</summary>
    public static List<SavedJob> Read(string text)
    {
        List<SavedJob> jobs = [];
        string[] parts = (text ?? "").Split(BetweenJobs);
        if (parts[0] != Version)
        {
            return jobs;
        }

        foreach (string part in parts.Skip(1))
        {
            string[] values = part.Split(BetweenValues);
            if (values.Length == 5
                && ulong.TryParse(values[0], NumberStyles.None, CultureInfo.InvariantCulture, out ulong vehicleId)
                && TryRead(values[1], out double x) && TryRead(values[2], out double y) && TryRead(values[3], out double z))
            {
                jobs.Add(new SavedJob(vehicleId, x, y, z, values[4] == "1", values[4] == "2"));
            }
        }

        return jobs;
    }

    /// <summary>
    /// The missing pieces between the end of the track and the planned end. 0 if that is not straight ahead: the player has
    /// built other track since then, or has turned the train.
    /// </summary>
    /// <param name="headingX">The direction of the track, with length 1.</param>
    /// <param name="headingZ"><inheritdoc cref="GetRemaining" path="/param[@name='headingX']"/></param>
    public int GetRemaining(double endX, double endY, double endZ, double headingX, double headingZ)
    {
        double missing = ((X - endX) * headingX) + ((Z - endZ) * headingZ);
        double sideways = ((X - endX) * headingZ) - ((Z - endZ) * headingX);
        return missing <= 0 || Math.Abs(sideways) > Tolerance || Math.Abs(Y - endY) > Tolerance
            ? 0
            : (int)Math.Round(missing / LayingJob.MetersPerPiece);
    }

    private static string Write(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static bool TryRead(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
