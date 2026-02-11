#!/bin/bash
# Prepare files for deployment to HostPapa

# Create deploy directory
rm -rf deploy
mkdir -p deploy/root
mkdir -p deploy/eels

# Copy HTML files to root (NOT index.html)
cp out/fyke-net-game.html deploy/root/
cp out/fyke-net-trap.html deploy/root/

# Copy assets to eels folder
cp -r out/_next deploy/eels/
cp -r out/assets deploy/eels/
cp out/config.json deploy/eels/

echo "Deploy files prepared in ./deploy/"
echo ""
echo "Upload instructions:"
echo "1. Upload contents of deploy/root/ to www.johnjaniganmills.ca/"
echo "2. Upload contents of deploy/eels/ to www.johnjaniganmills.ca/eels/"
echo ""
echo "Your URLs will be:"
echo "  - www.johnjaniganmills.ca/fyke-net-game.html"
echo "  - www.johnjaniganmills.ca/fyke-net-trap.html"
