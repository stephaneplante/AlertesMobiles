#!/bin/bash
echo "Step 1/3: Publishing the server application..."
dotnet publish serveur/Serveur.Api -c Release -o ./publish/serveur

if [ $? -ne 0 ]; then
  echo "Error: Server publish failed."
  exit 1
fi

echo "Step 2/3: Entering server details..."
read -p "Enter username: " username
read -p "Enter server name: " server_name

echo "Step 3/3: Copying published files to the server..."
scp -r ./publish/serveur/* $username@$server_name:/opt/AlertesMobiles/