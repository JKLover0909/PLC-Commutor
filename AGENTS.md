# AGENTS.md

## Overview
`MKAC_LD_ULD_Gateway_WS` — a .NET Framework 4.7.2 Windows Service that acts as a gateway between factory PLCs (Omron FINS, Mitsubishi MC protocol, Keyence) and an MMS web API: it polls the API for machine connection details, reads PLC data on a timer, and posts it back.

## Layout
- `MKAC_LD_ULD_Gateway_WS/MKAC_LD_ULD_GATEWAY_WS.sln` — Visual Studio solution.
- `ClassLibrary/` — core logic: `MainCore.cs` (loop), `PLC/` (Omron, Mitsubishi MC protocol), `Service/MMSCommunication.cs` (API client), `Common/` (config, HTTP, logging helpers), `Model/` (API DTOs).
- `WindowsService/` — service host (`Service.cs`, `ProjectInstaller`), `App.config` with all runtime settings (API addresses, token, PLC type/IP/port, intervals).
- `WindowsService/bin/Debug/` — tracked deployment bundle (install/remove `.bat`, `listIp.txt`, binaries); `ClassLibrary/bin/` is build output and ignored.

## Commands
- Build: open the `.sln` in Visual Studio, or `msbuild MKAC_LD_ULD_GATEWAY_WS.sln /p:Configuration=Debug` (Windows, .NET Framework 4.7.2).
- Install/remove as service: `WindowsService/bin/Debug/Install app to service.bat` / `Remove app service.bat` (run as admin).
- Set `ShowConsole=true` in `App.config` to run as a console app for debugging.

## Rules
- Never commit the real API `Token` or production addresses: `App.config` holds the placeholder `YOUR_MMS_API_TOKEN`; keep real values only in the deployed config.
- Do not commit `bin/`/`obj/` build output (gitignored), except the existing deployment bundle.
- PLC register addresses and reset commands in `App.config` are tied to the machine program; do not change them without being asked.
