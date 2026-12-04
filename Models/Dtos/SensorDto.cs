namespace DravusSensorPanel.Models.Dtos;

using DravusSensorPanel.Models.Sensors;
using LibreHardwareMonitor.Hardware;

public class SensorDto {
    public string? Source { get; set; }
    public string? SourceId { get; set; }
    public string? Hardware { get; set; }
    public string? Name { get; set; }
    public SensorType? SensorType { get; set; }

    public static SensorDto FromSensor(Sensor sensor) => new() {
        Source = sensor.Source,
        SourceId = sensor.SourceId,
        Hardware = sensor.Hardware,
        Name = sensor.Name,
        SensorType = sensor.Type,
    };
}
