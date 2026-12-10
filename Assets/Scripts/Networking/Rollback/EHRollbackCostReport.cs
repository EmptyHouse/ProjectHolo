using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Debug = UnityEngine.Debug;

namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// Editor debugging aid: measures how long each serializable type takes to save and load, and how much it
    /// allocates, then logs the most expensive types. Use it to decide which components to migrate to binary state
    /// first. Turn it on with "Rollback Cost Report" on the EHCheatComponent (needs the rollback test running, since
    /// local matches only save while it is on).
    /// </summary>
    public sealed class EHRollbackCostReport
    {
        private struct FCost
        {
            public long SaveTicks;
            public long LoadTicks;
            public long SaveBytes;
            public long LoadBytes;
            public int SavedObjects;
            public int LoadedObjects;
            public bool IsBinary;
        }

        private readonly Dictionary<Type, FCost> Costs = new Dictionary<Type, FCost>();
        private int Saves;
        private int Loads;
        private long SaveStartTicks;
        private long SaveStartBytes;
        private static bool AllocationCountingWorks = true;

        public bool IsEnabled;
        /// <summary>
        /// Log a report after this many saves, then start counting again
        /// </summary>
        public int SavesPerReport = 600;

        public void BeginObject()
        {
            SaveStartBytes = AllocatedBytes();
            SaveStartTicks = Stopwatch.GetTimestamp();
        }

        public void EndObject(Type ObjectType, bool IsLoad, bool IsBinary)
        {
            long Ticks = Stopwatch.GetTimestamp() - SaveStartTicks;
            long Bytes = AllocatedBytes() - SaveStartBytes;
            Costs.TryGetValue(ObjectType, out FCost Cost);
            if (IsLoad)
            {
                Cost.LoadTicks += Ticks;
                Cost.LoadBytes += Bytes;
                ++Cost.LoadedObjects;
            }
            else
            {
                Cost.SaveTicks += Ticks;
                Cost.SaveBytes += Bytes;
                ++Cost.SavedObjects;
            }
            Cost.IsBinary = IsBinary;
            Costs[ObjectType] = Cost;
        }

        public void EndLoad() => ++Loads;

        public void EndSave()
        {
            if (++Saves < SavesPerReport) return;
            Debug.Log(BuildReport());
            Costs.Clear();
            Saves = 0;
            Loads = 0;
        }

        private string BuildReport()
        {
            List<KeyValuePair<Type, FCost>> Sorted = new List<KeyValuePair<Type, FCost>>(Costs);
            Sorted.Sort((A, B) => (B.Value.SaveTicks + B.Value.LoadTicks).CompareTo(A.Value.SaveTicks + A.Value.LoadTicks));

            double UsPerTick = 1_000_000.0 / Stopwatch.Frequency;
            int LoadCount = Math.Max(Loads, 1);
            long TotalSaveTicks = 0, TotalLoadTicks = 0, TotalSaveBytes = 0;
            foreach (KeyValuePair<Type, FCost> Entry in Sorted)
            {
                TotalSaveTicks += Entry.Value.SaveTicks;
                TotalLoadTicks += Entry.Value.LoadTicks;
                TotalSaveBytes += Entry.Value.SaveBytes;
            }

            StringBuilder Report = new StringBuilder();
            Report.AppendLine($"[Rollback] Cost per type over {Saves} saves and {Loads} loads. " +
                              $"Total per save: {TotalSaveTicks * UsPerTick / Saves:F1} us, {TotalSaveBytes / (double)Saves:F0} B allocated. " +
                              $"Total per load: {TotalLoadTicks * UsPerTick / LoadCount:F1} us" +
                              (AllocationCountingWorks && TotalSaveBytes > 0 ? "" : " (allocation counting returned nothing: probably not supported by this runtime, so ignore the B columns)"));
            Report.AppendLine("Type | path | objects | save us | save B | load us | load B   (per save / per load, all objects of the type)");
            foreach (KeyValuePair<Type, FCost> Entry in Sorted)
            {
                FCost Cost = Entry.Value;
                Report.AppendLine($"{Entry.Key.Name} | {(Cost.IsBinary ? "bytes" : "holder")} | " +
                                  $"{Cost.SavedObjects / (double)Saves:F1} | " +
                                  $"{Cost.SaveTicks * UsPerTick / Saves:F1} | {Cost.SaveBytes / (double)Saves:F0} | " +
                                  $"{Cost.LoadTicks * UsPerTick / LoadCount:F1} | {Cost.LoadBytes / (double)LoadCount:F0}");
            }
            return Report.ToString();
        }

        private static long AllocatedBytes()
        {
            if (!AllocationCountingWorks) return 0;
            try
            {
                return GC.GetAllocatedBytesForCurrentThread();
            }
            catch (Exception)
            {
                AllocationCountingWorks = false;
                return 0;
            }
        }
    }
}
