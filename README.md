# MCU Timeline

A Jellyfin 12.4+ plugin that keeps a collection of your MCU films in story order. By asuunn.

## Install
1. In Jellyfin, open Dashboard > Plugins > Manage Repositories and add:
   `https://raw.githubusercontent.com/asuunn/jellyfin-mcu-timeline/main/manifest.json`
2. Install **MCU Timeline** from the plugin list and restart Jellyfin.
3. Open Collections > MCU Timeline Order.

Films only, matched by title and year. The collection updates at startup and every 12 hours.

## Release a new version
GitHub > Actions > Release > Run workflow, and enter a higher version number.

Order based on the IMDb list "MCU Chronological Order" by JackBauerCZE.
Not affiliated with Marvel or Jellyfin.
