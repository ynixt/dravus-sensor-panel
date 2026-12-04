using DravusSensorPanel.Models.Sensors;
using DravusSensorPanel.Models.Units;
using DravusSensorPanel.Models.Dtos;

namespace DravusSensorPanel.Models;

public abstract class PanelItemSensor : PanelItem {
    protected Sensor? _sensor;
    protected Unit? _unit;
    private SensorDto? _unresolvedSensor;
    private UnitDto? _unresolvedUnit;

    public Sensor? Sensor {
        get => _sensor;
        set {
            if ( !SetField(ref _sensor, value) ) return;

            _unresolvedSensor = null;
            _unresolvedUnit = null;
            SensorChanged(value);
        }
    }

    public Unit? Unit {
        get => _unit;
        set {
            if ( !SetField(ref _unit, value) ) return;
            UnitChanged(value);
        }
    }

    internal void KeepUnresolvedBinding(SensorDto? sensor, UnitDto? unit) {
        _unresolvedSensor = sensor;
        _unresolvedUnit = unit;
    }

    protected void CopyUnresolvedBindingTo(PanelItemSensor target) {
        target.KeepUnresolvedBinding(_unresolvedSensor, _unresolvedUnit);
    }

    protected SensorDto? GetSensorBinding() {
        return Sensor == null ? _unresolvedSensor : SensorDto.FromSensor(Sensor);
    }

    protected UnitDto? GetUnitBinding() => Unit?.ToDto() ?? _unresolvedUnit;

    protected virtual void SensorChanged(Sensor? _) {
    }

    protected virtual void UnitChanged(Unit? _) {
    }
}
