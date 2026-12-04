using System;
using DravusSensorPanel.Models.Dtos;
using DravusSensorPanel.Repositories;

namespace DravusSensorPanel.Services;

public sealed class SensorPanelMigrations(SensorRepository sensors, UnitRepository units) {
    // Add each new version here in ascending order. Published steps must stay available for older panels.
    private readonly (int Version, Action<SensorPanelDto> Apply)[] _steps = [
        (2, new V002_RebindHardwareSensors(sensors, units).Apply),
    ];

    internal void Apply(SensorPanelDto panel) {
        foreach ( var step in _steps ) {
            if ( step.Version <= panel.SdkVersion ) continue;

            step.Apply(panel);
            panel.SdkVersion = step.Version;
        }

        if ( panel.SdkVersion != SensorPanelDto.CurrentSdkVersion ) {
            throw new InvalidOperationException("A migration for the current panel SDK version is missing.");
        }
    }
}
