# ThunderFlash

ThunderFlash is simple multi-platform app that flashes raw disks images into physical devices. 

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
(Pending store review – available soon)
Terminal:
```
winget install SMPApps.ThunderFlash
```

*(You can download installer manually from Releases (https://github.com/SMPApps/ThunderFlash/releases)).*

### Linux (Snapcraft)
(Pending store review – available soon)
Bash:
```
sudo snap install thunderflash
```

*(You can download installer manually from Releases (https://github.com/SMPApps/ThunderFlash/releases)).*

**Important (Linux permissions):** 
Due to Snap sandbox security, you need to manually connect the disk access interfaces after installation:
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


## License
Distributed under the MIT License. See `LICENSE` for more information.
