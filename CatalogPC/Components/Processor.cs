using CatalogPC.Models;
using FuzzySharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CatalogPC.Components
{
    internal class Processor
    {
        public class CPU : ModelOne.Component
        {
            [JsonPropertyName("opendb_id")] public string ProcessorId { get; set; }
            [JsonPropertyName("socket")] public string Socket { get; set; }
            [JsonPropertyName("cores")] public CpuCores Cores { get; set; }
            [JsonPropertyName("clocks")] public CpuClocks Clocks { get; set; }
            [JsonPropertyName("specifications")] public CpuSpecs Specs { get; set; }
            [JsonPropertyName("metadata")] public Meta Metadata { get; set; }
            [JsonPropertyName("series")] public string Series { get; set; }

            [JsonPropertyName("microarchitecture")] public string Architecture { get; set; }

            [JsonIgnore]
            public IndexPower IndexPower { get; }

            public CPU()
            {
                IndexPower = new IndexPower(this);
            }
        }

        public class IndexPower
        {
            private readonly CPU _cpu;

            public IndexPower(CPU cpu)
            {
                _cpu = cpu;
            }

            //public double Kcpu => ArchMPL * (Math.Sqrt(_cpu.Cores.Total / 8.00)) * ScoreINT;
            public double Kcpu => ArchMPL * (Math.Sqrt(_cpu.Cores.Total / 8.00)) ;
            public double ScoreINT;
            public string Score
            {
                get
                {
                    if (RawScore <= 0)
                        return "Индекс мощности: Нет данных";
                    double MaxReferenceScore = 235;
                    double ratio = RawScore / MaxReferenceScore;
                    double finalScore = Math.Pow(ratio, 0.55) * 100;
                    ScoreINT = Math.Clamp(finalScore, 1, 100) * ArchMPL;
                    return $"Индекс мощности: {Math.Clamp((int)finalScore, 1, 100)}";
                    //return $"Индекс мощности: {Math.Clamp((int)finalScore, 1, 100)}";
                }
            }

            public double ArchMPL => ArchitectureMultiplier(_cpu.Series, _cpu.Architecture);
            public double PowerCores => _cpu.Cores.Total * _cpu.Clocks.Performance.Base;
            public double RawScore => CalculateRawScore(_cpu.Cores.Total, _cpu.Clocks.Performance.Base, _cpu.Series, _cpu.Architecture);
            private static double CalculateRawScore(int Cores, double Clock, string Series, string Arch)
            {
                if (Cores <= 0 || Clock <= 0)
                    return 0;

                double PowerCores = Cores * Clock;
                double RawScore = PowerCores * ArchitectureMultiplier(Series, Arch);
                return RawScore;
            }

            public static double ArchitectureMultiplier(string Series, string Arch)
            {
                if (string.IsNullOrWhiteSpace(Series))
                    return 0;
                if (string.IsNullOrWhiteSpace(Arch))
                    return 0;
                //Интел процессоры
                //Нужно добавить Xeon
                if (Series.Contains("Ultra") && Series.Contains("300")) return 1.68;
                if (Series.Contains("Ultra") && Series.Contains("200")) return 1.55;
                if (Series.Contains("14000") || Series.Contains("13000")) return 1.42;
                if (Series.Contains("12000")) return 1.38;
                if (Series.Contains("11000")) return 1.18;
                if (Series.Contains("10000")) return 1.0;
                if (Series.Contains("9000") || (Series.Contains("8000"))) return 0.98;
                if (Series.Contains("7000") || Series.Contains("6000")) return 0.90;
                if (Series.Contains("5000") || Series.Contains("4000")) return 0.80;
                if (Series.Contains("3000") || Series.Contains("2000")) return 0.70;
                if (Series.Contains("Pentium")) return 0.50;
                if (Series.Contains("Celeron")) return 0.45;

                //AMD
                if (Arch.Contains("Zen 6") || Arch.Contains("Zen 6c")) return 1.95;
                if (Arch.Contains("Zen 5") || Arch.Contains("Zen 5c")) return 1.62;
                if (Arch.Contains("Zen 4") || Arch.Contains("Zen 4c")) return 1.40;
                if (Arch.Contains("Zen 3")) return 1.24;
                if (Arch.Contains("Zen 2")) return 1.05;
                if (Arch.Contains("Zen+")) return 0.92;
                if (Arch.Contains("Zen")) return 0.88;
                if (Arch.Contains("Excavator")) return 0.58;
                if (Arch.Contains("Steamroller")) return 0.52;
                if (Arch.Contains("Piledriver")) return 0.46;
                if (Arch.Contains("Bulldozer")) return 0.45;
                return 0.40;
            }
        }

        public class CpuClocks
        {
            [JsonPropertyName("performance")] public Performance Performance { get; set; }
        }

        public class Performance
        {
            [JsonPropertyName("base")] public float Base { get; set; }
            [JsonPropertyName("boost")] public float Boost { get; set; }
        }

        public class CpuCores
        {
            public string CoresThreads => $"Ядра: {Total} | Потоки: {Threads}";
            [JsonPropertyName("total")] public int Total { get; set; }
            [JsonPropertyName("threads")] public int Threads { get; set; }
        }

        public class CpuSpecs
        {
            [JsonPropertyName("memory")] public CpuMemory Memory { get; set; }
            [JsonPropertyName("tdp")] public int? Tdp { get; set; }

            [JsonPropertyName("integratedGraphics")] public IntegratedGraphics Graphics { get; set; }
            [JsonPropertyName("eccSupport")] public bool ECCMemorySupport { get; set; }
            public string ECCMemorySupportLabel => ECCMemorySupport != false ? $"Поддержка серверной памяти" : "Не поддерживает серверную память";
        }

        public class IntegratedGraphics
        {
            [JsonPropertyName("model")] public string GraphicsCore { get; set; }
            public string GraphicsCoreLabel => GraphicsCore != "None" ? $"Графическое ядро: {GraphicsCore}" : "Нет встроенного графического ядра";

        }

        public class CpuMemory
        {
            public string MemoryTypes => Types.Count != 0 ? string.Join(", ", Types) : "Не указано";

            [JsonPropertyName("maxSupport")] public int? MaxRAM { get; set; }
            public string MaxRAMLabel => MaxRAM != null ? $"{MaxRAM}GB" : "Не указано";

            [JsonPropertyName("types")] public List<string> Types { get; set; }
            //public string MemoryType = ($"Types {Types[0]} ");
        }

        public class Meta
        {
            [JsonPropertyName("name")] public string Name { get; set; }
            [JsonPropertyName("variant")] public string Variant { get; set; }

        }


    }

}