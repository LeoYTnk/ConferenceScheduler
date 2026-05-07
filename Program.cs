using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ConferenceScheduler
{
    class Program
    {
        static void Main(string[] args)
        {
            var filePath = args.Length > 0 ? args[0] : "Palestras.txt";

            if (!File.Exists(filePath))
            {
                Console.WriteLine($"Arquivo não encontrado: {filePath}");
                Console.WriteLine("Uso: dotnet run [caminho-do-arquivo.txt]");
                Console.WriteLine("     dotnet run                          (usa Palestras.txt na pasta atual)");
                return;
            }

            try
            {
                var lines = File.ReadAllLines(filePath)
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .ToList();

                Console.WriteLine("Gerenciamentor de Conferencias");
                Console.WriteLine($"Arquivo: {filePath}");

                var talks = TalkParser.Parse(lines);
                Console.WriteLine($"{talks.Count} palestras lidas\n");

                var scheduler = new ConferenceScheduler();
                var tracks = scheduler.Schedule(talks);
                ConferencePrinter.Print(tracks);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao processar o arquivo: {ex.Message}");
            }
        }
    }

    //ideally i would put these on their own folder, but eh
    #region Models
    public class Talk
    {
        public string Title { get; set; }
        public int DurationMinutes { get; set; }
        public bool IsLightning => DurationMinutes == 5;

        public string DurationLabel =>
            IsLightning ? "relâmpago" : $"{DurationMinutes}min";

        public override string ToString() => $"{Title} {DurationLabel}";
    }

    public class Session
    {
        public TimeSpan Start { get; }
        public TimeSpan End { get; }
        public List<(TimeSpan Time, Talk Talk)> ScheduledTalks { get; } = new();

        public Session(TimeSpan start, TimeSpan end)
        {
            Start = start;
            End = end;
        }

        public int AvailableMinutes =>
            (int)(End - Start).TotalMinutes - ScheduledTalks.Sum(t => t.Talk.DurationMinutes);

        public TimeSpan NextSlot =>
            Start + TimeSpan.FromMinutes(ScheduledTalks.Sum(t => t.Talk.DurationMinutes));

        public bool TryAdd(Talk talk)
        {
            if (talk.DurationMinutes > AvailableMinutes)
                return false;
            ScheduledTalks.Add((NextSlot, talk));
            return true;
        }
    }

    public class Track
    {
        public int Number { get; }
        public Session Morning { get; }
        public Session Afternoon { get; }

        public Track(int number)
        {
            Number = number;
            Morning = new Session(new TimeSpan(9, 0, 0), new TimeSpan(12, 0, 0));
            Afternoon = new Session(new TimeSpan(13, 0, 0), new TimeSpan(17, 0, 0));
        }

        public TimeSpan NetworkingTime
        {
            get
            {
                var afterTalks = Afternoon.NextSlot;
                if (afterTalks < new TimeSpan(16, 0, 0)) return new TimeSpan(16, 0, 0);
                if (afterTalks > new TimeSpan(17, 0, 0)) return new TimeSpan(17, 0, 0);
                return afterTalks;
            }
        }
    }
    #endregion

    public static class TalkParser
    {
        public static List<Talk> Parse(IEnumerable<string> lines)
        {
            var talks = new List<Talk>();
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed)) continue;

                int duration;
                string title;

                if (trimmed.EndsWith("relâmpago", StringComparison.OrdinalIgnoreCase))
                {
                    title = trimmed[..^"relâmpago".Length].Trim();
                    duration = 5;
                }
                else
                {
                    var lastSpace = trimmed.LastIndexOf(' ');
                    var durationPart = trimmed[(lastSpace + 1)..];
                    duration = int.Parse(durationPart.Replace("min", ""));
                    title = trimmed[..lastSpace].Trim();
                }

                talks.Add(new Talk { Title = title, DurationMinutes = duration });
            }
            return talks;
        }
    }


    public class ConferenceScheduler
    {
        public List<Track> Schedule(List<Talk> talks)
        {
            var sorted = talks.OrderByDescending(t => t.DurationMinutes).ToList();
            var tracks = new List<Track>();
            var remaining = new List<Talk>(sorted);

            while (remaining.Count > 0)
            {
                var track = new Track(tracks.Count + 1);
                tracks.Add(track);
                FillSession(track.Morning, remaining);
                FillSession(track.Afternoon, remaining);
            }

            return tracks;
        }

        private static void FillSession(Session session, List<Talk> remaining)
        {
            bool placed;
            do
            {
                placed = false;
                var candidate = remaining
                    .Where(t => t.DurationMinutes <= session.AvailableMinutes)
                    .OrderByDescending(t => t.DurationMinutes)
                    .FirstOrDefault();

                if (candidate != null)
                {
                    session.TryAdd(candidate);
                    remaining.Remove(candidate);
                    placed = true;
                }
            } while (placed && session.AvailableMinutes > 0);
        }
    }

    public static class ConferencePrinter
    {
        public static void Print(List<Track> tracks)
        {
            foreach (var track in tracks)
            {
                Console.WriteLine($"Trilha {track.Number}:");

                foreach (var (time, talk) in track.Morning.ScheduledTalks)
                    Console.WriteLine($"  {FormatTime(time)} {talk}");

                Console.WriteLine($"  {FormatTime(new TimeSpan(12, 0, 0))} Almoço");

                foreach (var (time, talk) in track.Afternoon.ScheduledTalks)
                    Console.WriteLine($"  {FormatTime(time)} {talk}");

                Console.WriteLine($"  {FormatTime(track.NetworkingTime)} Networking Event");
                Console.WriteLine();
            }
        }

        private static string FormatTime(TimeSpan t) =>
            $"{t.Hours:D2}:{t.Minutes:D2}H";
    }
}