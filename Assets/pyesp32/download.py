import urllib.request
import sys
import time

url = "https://micropython.org/resources/firmware/ESP32_GENERIC-20260406-v1.28.0.bin"
filename = "esp32-firmware.bin"

print(f"Starting download from {url} to {filename}...", flush=True)
try:
    req = urllib.request.Request(
        url, 
        headers={'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)'}
    )
    with urllib.request.urlopen(req) as response:
        total_size = int(response.info().get('Content-Length', 0))
        block_size = 1024 * 8
        downloaded = 0
        
        with open(filename, 'wb') as f:
            while True:
                buffer = response.read(block_size)
                if not buffer:
                    break
                f.write(buffer)
                downloaded += len(buffer)
                percent = (downloaded / total_size) * 100 if total_size else 0
                print(f"Downloaded {downloaded}/{total_size} bytes ({percent:.1f}%)", flush=True)
                
    print("Download completed successfully!", flush=True)
except Exception as e:
    print(f"Error occurred: {e}", flush=True)
    sys.exit(1)
