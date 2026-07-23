import network

# Configure Access Point Mode
ap = network.WLAN(network.AP_IF)
ap.active(True)
ap.config(essid='ESP32-LED-Controller', password='password123', authmode=network.AUTH_WPA_WPA2_PSK)

print("Access Point Configured!")
print("SSID: ESP32-LED-Controller")
print("Password: password123")
print("IP Address:", ap.ifconfig()[0])
