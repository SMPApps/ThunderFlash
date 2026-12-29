# ThunderFlash

ThunderFlash is simple multi-platform app that flashes raw disks images into physical devices. 

## Screenshots
![Flashing](Screenshots/flashing.png)

## Features
- Multi-platform: Windows and Linux
- GUI and CLI interface
- Dark and light mode support
- Simple usage: choose device, image and flash
- Powerful: maximum speed of flashing (limited to maximum device speed)
- Resource-efficient: small app size, low RAM usage
- Compressed device images support (also encrypted archives)
- Safety: non-removable devices (e.g. system drive) are disallowed

## Installation

### Windows (Winget)
> [!WARNING]
> Application is still not avaible in store due to waiting for human review.

Terminal:
```
winget install SMPApps.ThunderFlash
```

*(You can download installer manually from Releases https://github.com/SMPApps/ThunderFlash/releases).*

### Linux (Snapcraft)
> [!WARNING]
> Application is still not avaible in store due to waiting for human review.

Bash:
```
sudo snap install thunderflash
```

*(You can download installer manually from Releases https://github.com/SMPApps/ThunderFlash/releases).*

**Important (Linux permissions):** 
Due to Snap sandbox security, you may need to manually connect that interfaces after installation:
Bash:
```
sudo snap connect thunderflash:udisks2
sudo snap connect thunderflash:removable-media
sudo snap connect thunderflash:raw-usb
sudo snap connect thunderflash:block-devices
sudo snap connect thunderflash:home
sudo snap connect thunderflash:hardware-observe
sudo snap connect thunderflash:mount-observe
```

### Building from source
Requirements:
 - git
 - dotnet
 
> [!WARNING]
> Dev branch includes unreleased version that may be unstable and broken. If you want to build stable version, build only from main branch.

 - Clone repository:
```
git clone https://github.com/SMPApps/ThunderFlash
```
 - Build projects ThunderFlash.GUI and ThunderFlash.CLI
```
dotnet publish -c Release -r [win/linux]-x64 --self-contained true -p:PublishSingleFile=true -o ./publish/[win/linux]-x64
```
 - Rename ThunderFlash.GUI main executable to thunderflashgui[.exe] and copy all build files to one folder.
 - Make sure ThunderFlash.CLI main exetublane name is thunderflash[.exe]


## Usage

### Gui
 - Launch app
 - Select device from devices list on the left of window
 - Click "..." and choose device image path
 - Click FLash button, accept warnings, and give app admin/root permissions


### CLI
Terminal/Bash:
```
thunderflash flash --devicePath [deviceRealPath] --imagePath [imagePath]
```

 - deviceRealPath - real path of device (on Windows \\.\PHYSICALDRIVEX, on Linux /dev/sdx), you can get it from command
```
thunderflash list-devices
```

 - imagePath - path to device image


## License
Distributed under the MIT License. See `LICENSE` for more information.
