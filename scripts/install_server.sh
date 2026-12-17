#!/bin/bash

log() {
    echo "[$(date '+%Y-%m-%d %H:%M:%S')] $1"
}

# Create user and group for the server if they don't exist
log "Checking for the alertesmobiles system user"
if ! id -u alertesmobiles >/dev/null 2>&1; then
    log "Creating the alertesmobiles system user"
    sudo useradd -r -s /bin/false alertesmobiles
else
    log "The alertesmobiles system user already exists"
fi

log "Checking for the alertesmobiles system group"
if ! getent group alertesmobiles >/dev/null 2>&1; then
    log "Creating the alertesmobiles system group"
    sudo groupadd -r alertesmobiles
else
    log "The alertesmobiles system group already exists"
fi

# add the user to the group if not already a member
log "Checking the alertesmobiles user group membership"
if ! id -nG alertesmobiles | tr ' ' '\n' | grep -qx 'alertesmobiles'; then
    log "Adding the alertesmobiles user to the alertesmobiles group"
    sudo usermod -a -G alertesmobiles alertesmobiles
else
    log "The alertesmobiles user is already in the alertesmobiles group"
fi

# Create the directory for the server if it doesn't exist
log "Checking the /opt/AlertesMobiles directory"
if [ ! -d "/opt/AlertesMobiles" ]; then
    log "Creating and configuring /opt/AlertesMobiles"
    sudo mkdir -p /opt/AlertesMobiles
    sudo chown alertesmobiles:alertesmobiles /opt/AlertesMobiles
    sudo chmod 755 /opt/AlertesMobiles
else
    log "The /opt/AlertesMobiles directory already exists"
fi

# Set up a systemd service for the server
log "Writing the AlertesMobiles systemd service"
sudo tee /etc/systemd/system/AlertesMobiles.service > /dev/null <<EOF
[Unit]
Description=AlertesMobiles - Service REST .NET
After=network.target

[Service]
User=alertesmobiles
Group=alertesmobiles
WorkingDirectory=/opt/AlertesMobiles
ExecStart=/usr/bin/dotnet /opt/AlertesMobiles/Serveur.Api.dll
Restart=always
RestartSec=10
KillSignal=SIGINT
SyslogIdentifier=AlertesMobiles-api
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS="http://0.0.0:2405"

[Install]
WantedBy=multi-user.target
EOF

# Enable and start the service
log "Reloading systemd configuration"
sudo systemctl daemon-reload
log "Enabling the AlertesMobiles service"
sudo systemctl enable AlertesMobiles.service
log "Starting the AlertesMobiles service"
sudo systemctl start AlertesMobiles.service
log "AlertesMobiles installation completed"
