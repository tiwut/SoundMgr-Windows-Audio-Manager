# SoundMgr — Windows Audio Manager

SoundMgr is a modern Windows audio management utility built with **.NET 8 WPF** and styled with **WPF-UI Fluent Design**. It provides central controls for system endpoints, individual app sessions, virtual audio devices, and audio profile configurations.

---

## Core Features

### 1. Devices Management
- **Central Endpoint Control:** View all playback and recording devices in a grid with current status (Active, Disabled, Unplugged).
- **Default Routing Control:** Buttons to easily set standard Default or Communication Default states for both output and input devices.
- **Volume & Mute:** Control volume levels and mute states per device with live indicator updates.
- **Failsafe Device Guard:** Allows "pinning" a preferred device. An active background watchdog scans every 5 seconds to restore your default devices if Windows changes them unexpectedly.

### 2. Bluetooth Headphone Profile Toggle (A2DP vs HFP)
- **Problem Solved:** Prevents Bluetooth headphones from falling back to hands-free (HFP) quality (8kHz mono) when Windows applications request mic access.
- **On-Demand Profile Switch:** Disable or enable the Hands-Free (HFP) Bluetooth profile with one click, forcing Windows to stay on the high-quality stereo (A2DP) audio profile.
- **Automatic Watchdog Failsafe:** The active watchdog monitors and enforces your BT preference if Windows re-enables the HFP profile upon device reconnection.

### 3. Application Sound Mixer
- **Application Routing:** Control volume and mute states for all active audio sessions on a per-app basis.
- **Search & Filter:** Instantly filter sessions by app name or process ID.
- **VU Peak Metering:** Dynamic, real-time audio volume level peak meters (Green, Amber, Red) updating every 80ms.
- **Multi-Instance Support:** App mixer volume modifications correctly apply across multi-process applications (like Google Chrome or Microsoft Edge).

### 4. Virtual Devices & Routing Guides
- **VB-Cable Integration:** Auto-detects virtual audio cable drivers (VB-Cable, VoiceMeeter, VAC) and provides active status indicators.
- **Interactive Routing Guide:** Input an app name and virtual endpoint to generate step-by-step custom instructions for streaming, recording, or audio loopbacks.

### 5. Custom Audio Profiles (Presets)
- **Configuration Snapshots:** Snapshot your active audio state (Default devices, Bluetooth modes, per-app volumes and mutes) under a custom name and emoji.
- **Quick Switch:** Save and apply custom profile presets to instantly switch your entire environment (e.g. Gaming, Video Call, Music, Streaming).
- **Persistent Storage:** Saved profiles are stored as JSON in `%AppData%\SoundMgr\profiles.json`.

---

## Build & Development Tools

A build and diagnostic command script `dev.cmd` is included at the root of the project. Simply execute it to see the build options:
- **`[1] Clean project`** — Cleans the compilation artifacts and removes the `dist` directory.
- **`[2] Build project`** — Compiles the codebase into a Release configuration inside the `dist\` folder.
- **`[3] Build & Run`** — Builds a Release binary and runs `dist\SoundMgr.exe` directly.

---

## Requirements & Tech Stack
- **OS:** Windows 10 / 11
- **Framework:** .NET 8.0 Windows WPF
- **Dependencies:**
  - `WPF-UI` (Modern UI components & styling)
  - `NAudio` (Core Audio, WASAPI, and MMDevice API wrappers)
  - `Newtonsoft.Json` (Serialization of custom profiles)
  - `System.Management` (WMI queries for Bluetooth PnP devices)
- **Permissions:** 
  - Standard user capability is supported on launch. 
  - Clicking the Bluetooth HFP toggle triggers a temporary PowerShell UAC elevation prompt (using `Verb="RunAs"`) which is required to disable or enable the hardware profile in the Windows device manager.
