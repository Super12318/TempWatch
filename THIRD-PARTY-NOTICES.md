# Third-Party Notices

温巡 · TempWatch includes or redistributes the following third-party components.

## LibreHardwareMonitor 0.9.6

- Project: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor
- License: Mozilla Public License 2.0 (MPL-2.0)
- Files: `LibreHardwareMonitorLib.dll` and the sensor-related runtime DLLs in the application directory
- Copyright: LibreHardwareMonitor contributors

The full MPL-2.0 text is included at `licenses/MPL-2.0.txt`.

## PawnIO 2.2.0

- Project: https://github.com/namazso/PawnIO
- Installer releases: https://github.com/namazso/PawnIO.Setup/releases
- License: GNU General Public License version 2 or later, with the PawnIO device-interface exception
- File: `deps/PawnIO_setup.exe`
- Copyright: namazso

PawnIO is a separate kernel driver installed by the user from the bundled official installer. 温巡 communicates with it only through its documented device I/O control interface.

## Other runtime libraries

The application directory also contains dependencies shipped with LibreHardwareMonitor 0.9.6, including HidSharp, DiskInfoToolkit, RAMSPDToolkit-NDD, BlackSharp.Core and their transitive .NET libraries. Those components remain under their respective upstream licenses; refer to the LibreHardwareMonitor distribution for details.

## Application code

The TempWatch application code in `src/TempWatch` was generated for this delivery and is provided as-is for local use.
