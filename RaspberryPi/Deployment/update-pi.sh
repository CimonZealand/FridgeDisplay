#!/bin/bash

REPO="/home/zealand/FridgeDisplay"

cd "$REPO" || exit 1

git fetch origin master

LOCAL=$(git rev-parse HEAD)
REMOTE=$(git rev-parse origin/master)

if [ "$LOCAL" != "$REMOTE" ]; then
    echo "New version found. Updating Raspberry Pi..."

    git pull --ff-only origin master

    sudo systemctl restart sensor.service

    echo "Update completed."
else
    echo "Already up to date."
fi