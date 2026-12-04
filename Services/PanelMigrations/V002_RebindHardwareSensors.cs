using System;
using System.Collections.Generic;
using System.Linq;
using DravusSensorPanel.Models.Dtos;
using DravusSensorPanel.Models.Sensors;
using DravusSensorPanel.Models.Units;
using DravusSensorPanel.Repositories;
using LibreHardwareMonitor.Hardware;

namespace DravusSensorPanel.Services;

// Libre Hardware Monitor 0.9.5 replaced WinRing0 with PawnIO on Windows. After the upgrade,
// some sensors can appear under new identifiers. Older saves can also have an empty binding
// if the previous identifier could not be resolved when the panel was saved.
//
// Visit sensor items throughout the panel, including groups, and keep valid identifiers.
// For a missing binding, compare available sensors with the saved hardware and sensor names
// or the generated item description. Use the saved source, type, and unit when available.
// Write back a unique match and its identifier, retaining a compatible display unit.
// The legacy LPC fan case recovers the percentage control when its RPM reading shares the
// same name and channel. Other ambiguous or unavailable bindings stay as they were.
internal sealed class V002_RebindHardwareSensors(SensorRepository sensors, UnitRepository units) {
    internal void Apply(SensorPanelDto panel) {
        List<Sensor> available = sensors.GetAllSensors();
        RebindItems(panel.Items, available);
    }

    private void RebindItems(IEnumerable<PanelItemDto>? items, List<Sensor> available) {
        foreach ( PanelItemDto item in items ?? [] ) {
            if ( item is PanelItemGroupDto group ) {
                RebindItems(group.Children, available);
            }
            else if ( item is PanelItemSensorDto binding ) {
                Rebind(binding, available);
            }
        }
    }

    private void Rebind(PanelItemSensorDto item, List<Sensor> available) {
        SensorDto? reference = item.Sensor;
        if ( reference is { Source: not null, SourceId: not null } &&
             item.AcceptsSensor(sensors.FindSensor(reference.Source, reference.SourceId)) ) {
            return;
        }

        SensorType? type = reference?.SensorType ?? GetTypeFromId(reference?.SourceId);
        Unit? savedUnit = units.GetUnitById(item.Unit?.Id);
        Sensor[] matches = available.Where(sensor =>
            item.AcceptsSensor(sensor) &&
            ( string.IsNullOrEmpty(reference?.Source) || reference.Source == sensor.Source ) &&
            ( type == null || type == sensor.Type ) &&
            ( item.Unit == null || IsCompatibleUnit(item.Unit.Id, savedUnit, sensor.Unit) ) &&
            MatchesIdentity(item, sensor)
        ).ToArray();

        Sensor? replacement = matches.Length == 1 ? matches[0] : null;
        if ( replacement == null && reference == null && item.Unit == null && matches.Length == 2 ) {
            replacement = FindLegacyFanPercentage(matches);
        }

        if ( replacement == null ) return;

        item.Sensor = SensorDto.FromSensor(replacement);
        item.Unit ??= replacement.Unit.ToDto();
    }

    private static bool MatchesIdentity(PanelItemSensorDto item, Sensor sensor) {
        if ( item.Sensor is { Hardware.Length: > 0, Name.Length: > 0 } reference ) {
            return SameName(reference.Hardware, sensor.Hardware) && SameName(reference.Name, sensor.Name);
        }

        string suffix = item switch {
            PanelItemChartDto => "chart",
            PanelItemObjectDto => "text",
            _ => "value",
        };
        string? description = item.Description;
        while ( description?.EndsWith(" (clone)", StringComparison.OrdinalIgnoreCase) == true ) {
            description = description[..^8];
        }

        return SameName(description, $"{sensor.Hardware} - {sensor.Name} - {suffix}");
    }

    private static bool SameName(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static SensorType? GetTypeFromId(string? id) {
        if ( id == null ) return null;

        string[] parts = id.Split('/');
        return parts.Length >= 3 && int.TryParse(parts[^1], out _) &&
               Enum.TryParse(parts[^2], ignoreCase: true, out SensorType type) && Enum.IsDefined(type)
            ? type
            : null;
    }

    private static bool IsCompatibleUnit(string id, Unit? saved, Unit candidate) =>
        id == candidate.Id ||
        ( saved is UnitUnitsNet from && candidate is UnitUnitsNet to && from.Value.GetType() == to.Value.GetType() );

    private static Sensor? FindLegacyFanPercentage(Sensor[] matches) {
        // Older motherboard panels could lose both the identifier and unit for the percentage item.
        // The same LPC channel can also publish an RPM sensor with the identical name.
        Sensor control = matches[0].Type == SensorType.Control ? matches[0] : matches[1];
        Sensor fan = ReferenceEquals(control, matches[0]) ? matches[1] : matches[0];
        if ( control.Type != SensorType.Control || fan.Type != SensorType.Fan ||
             control.Source != "libre-hardware" || fan.Source != control.Source ||
             !control.SourceId.StartsWith("/lpc/", StringComparison.Ordinal) ||
             !SameName(control.Hardware, fan.Hardware) || !SameName(control.Name, fan.Name) ) {
            return null;
        }

        return control.SourceId.Replace("/control/", "/fan/", StringComparison.Ordinal) == fan.SourceId ? control : null;
    }
}
