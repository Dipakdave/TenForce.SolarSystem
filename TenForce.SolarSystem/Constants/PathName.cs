using System;
using System.IO;

namespace TenForce.SolarSystem.Constants
{
    public static class PathName
    {
        public static readonly string ProjectDirectory = Environment.CurrentDirectory;
        public static readonly string PathToOutputFolder = Path.Combine(ProjectDirectory, FileOutputFolder);
        public const string FileOutputFolder = "FileOutput";
        public const string AllMoonsAndTheirMassFile = "AllMoonsAndTheirMass.csv";
        public const string AllPlanetsAndTheirMoonsFile = "AllPlanetsAndTheirMoons.csv";
        public const string AllPlanetsAndTheirAverageMoonTemperatureFile = "AllPlanetsAndTheirAverageMoonTemperature.csv";
        public const string AllPlanetsAndTheirAverageMoonGravityFile = "AllPlanetsAndTheirAverageMoonGravity.csv";
    }
}
