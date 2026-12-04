using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using DravusSensorPanel.Enums;
using DravusSensorPanel.Models.Dtos;
using DravusSensorPanel.Serialization.Converters;
using DravusSensorPanel.Serialization.Inspectors;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace DravusSensorPanel.Services;

public class SensorPanelFileService {
    public const string DefaultSensorPanelPath = "sensorpanel.yaml";

    private readonly SensorPanelMigrations _migrations;
    private readonly List<IYamlTypeConverter> _converters = [new FontFamilyYamlConverter(), new ColorYamlConverter()];

    public SensorPanelFileService(SensorPanelMigrations migrations) {
        _migrations = migrations;
    }

    public void Save(SensorPanelDto panel, string filePath) {
        panel.SdkVersion = Math.Max(panel.SdkVersion, SensorPanelDto.CurrentSdkVersion);
        Write(panel, filePath);
    }

    public void InstallImportedPanel(string sourcePath, int displayIndex) {
        SensorPanelDto panel = Read(sourcePath) ?? throw new InvalidDataException("The imported panel is empty.");
        panel.X = 0;
        panel.Y = 0;
        panel.DisplayIndex = displayIndex;
        Write(panel, DefaultSensorPanelPath);
    }

    public async Task<SensorPanelDto?> LoadWithMigrationAsync(string path, Func<Task<bool>> confirmMigration) {
        SensorPanelDto? panel = Read(path);
        if ( panel == null || panel.SdkVersion >= SensorPanelDto.CurrentSdkVersion || !await confirmMigration() ) {
            return panel;
        }

        _migrations.Apply(panel);
        Save(panel, path);
        return Read(path);
    }

    private void Write(SensorPanelDto panel, string filePath) {
        SerializerBuilder sb = new SerializerBuilder()
                               .WithTypeInspector(x => new SortedTypeInspector(x))
                               .WithNamingConvention(UnderscoredNamingConvention.Instance);

        foreach ( IYamlTypeConverter converter in _converters ) {
            sb.WithTypeConverter(converter);
        }

        ISerializer serializer = sb.Build();

        string yaml = serializer.Serialize(panel);
        string fullPath = Path.GetFullPath(filePath);
        string temporaryPath = $"{fullPath}.{Guid.NewGuid():N}.tmp";
        try {
            File.WriteAllText(temporaryPath, yaml);
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally {
            File.Delete(temporaryPath);
        }
    }

    private SensorPanelDto? Read(string path) {
        if ( !File.Exists(path) ) {
            return null;
        }

        string yaml = File.ReadAllText(path);
        if ( string.IsNullOrWhiteSpace(yaml) ) {
            return null;
        }

        DeserializerBuilder db = new DeserializerBuilder()
                                 .WithNamingConvention(UnderscoredNamingConvention.Instance)
                                 .IgnoreUnmatchedProperties()
                                 .WithTypeDiscriminatingNodeDeserializer(o => {
                                     var keyMappings = new Dictionary<string, Type>(StringComparer.Ordinal) {
                                         [SensorPanelItemType.Label.ToString()] = typeof(PanelItemLabelDto),
                                         [SensorPanelItemType.SensorValue.ToString()] = typeof(PanelItemValueDto),
                                         [SensorPanelItemType.SensorChart.ToString()] = typeof(PanelItemChartDto),
                                         [SensorPanelItemType.Image.ToString()] = typeof(PanelItemImageDto),
                                         [SensorPanelItemType.SensorObject.ToString()] = typeof(PanelItemObjectDto),
                                         [SensorPanelItemType.Group.ToString()] = typeof(PanelItemGroupDto),
                                     };

                                     o.AddKeyValueTypeDiscriminator<PanelItemDto>("type", keyMappings);
                                 });


        foreach ( IYamlTypeConverter converter in _converters ) {
            db.WithTypeConverter(converter);
        }

        return db.Build().Deserialize<SensorPanelDto>(yaml);
    }
}
