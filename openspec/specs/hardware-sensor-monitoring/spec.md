# Hardware Sensor Monitoring Specification

## Purpose

Display readings from supported hardware and document the Windows setup needed to access those sensors.

## Requirements

### Requirement: Report hardware timing readings

The application SHALL expose supported hardware timing readings in nanoseconds.

#### Scenario: A timing sensor supplies a reading

- **WHEN** hardware monitoring returns a timing measurement in nanoseconds
- **THEN** the application exposes the measurement with the nanosecond unit and continues collecting sensor readings

### Requirement: Document Windows driver setup

The README SHALL explain that PawnIO is required on Windows for sensors that depend on driver-level hardware access and that Libre Hardware Monitor switched from WinRing0 to PawnIO in version 0.9.5.

#### Scenario: A Windows user prepares to monitor hardware

- **WHEN** the user reads the Windows installation instructions
- **THEN** the README explains how to get the official PawnIO installer, install the signed edition, and open Dravus Sensor Panel to check for sensor readings

### Requirement: Version panel files

The application SHALL store a panel SDK version in the panel YAML. It SHALL interpret a missing version as SDK 1 and write the current SDK version on manual and automatic saves of older panels.

#### Scenario: An older panel is saved after migration was declined

- **WHEN** an older panel is saved manually or automatically after the user declines migration
- **THEN** the saved panel carries the current SDK version and the next opening skips the migration prompt

### Requirement: Confirm migration of older panels

The application SHALL ask before migrating an older panel when opening it at startup or after import. Accepted migrations SHALL run in version order, save the migrated panel, and load the saved result.

#### Scenario: The user accepts migration

- **WHEN** the user accepts the prompt for a panel with an older SDK version
- **THEN** the application applies the applicable migrations in version order, saves the updated panel with the current SDK version, and reloads it from disk

#### Scenario: The user declines migration

- **WHEN** the user declines the prompt and the panel has yet to be saved again
- **THEN** unresolved readings remain blank and the next opening offers migration again

### Requirement: Recover legacy sensor bindings

When migrating an older panel, the application SHALL preserve valid bindings and recover missing bindings for any supported sensor type when the available sensor can be determined from the saved reference or description. The application SHALL retain unresolved references when no corresponding sensor can be determined.

#### Scenario: An identifier changed or was lost

- **WHEN** an older sensor binding is missing or unavailable and the saved information identifies a compatible reading
- **THEN** the application binds the item to that reading, preserves a compatible saved display unit, and records the current sensor identifier

#### Scenario: The corresponding sensor cannot be determined

- **WHEN** the migration cannot identify a corresponding available reading
- **THEN** the item remains unbound and any saved reference is preserved
