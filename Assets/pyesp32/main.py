import machine
import socket
import json

# Initialize GPIO pins
pins = {
    # LEDs
    "hall": machine.Pin(2, machine.Pin.OUT),
    "bed1": machine.Pin(4, machine.Pin.OUT),
    "bed2": machine.Pin(5, machine.Pin.OUT),
    # Fans (L298N direction lines)
    "f1_a": machine.Pin(13, machine.Pin.OUT), # Changed from 18 to 13
    "f1_b": machine.Pin(14, machine.Pin.OUT), # Changed from 19 to 14
    "f2_a": machine.Pin(21, machine.Pin.OUT),
    "f2_b": machine.Pin(22, machine.Pin.OUT)
}

# Set everything off initially
for p in pins.values():
    p.off()

# Define HTML page with embedded CSS/JS (sleek dark mode dashboard)
html = """<!DOCTYPE html>
<html>
<head>
    <title>ESP32 Dashboard</title>
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <style>
        * { box-sizing: border-box; margin: 0; padding: 0; }
        body {
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
            background: linear-gradient(135deg, #0f172a, #1e1b4b);
            color: #f8fafc;
            min-height: 100vh;
            display: flex;
            flex-direction: column;
            align-items: center;
            padding: 20px;
        }
        .container {
            max-width: 500px;
            width: 100%;
            background: rgba(255, 255, 255, 0.05);
            backdrop-filter: blur(10px);
            border: 1px solid rgba(255, 255, 255, 0.1);
            border-radius: 20px;
            padding: 25px 15px;
            box-shadow: 0 10px 30px rgba(0, 0, 0, 0.5);
            text-align: center;
        }
        h1 {
            font-size: 1.8rem;
            margin-bottom: 5px;
            background: linear-gradient(to right, #38bdf8, #818cf8);
            -webkit-background-clip: text;
            -webkit-text-fill-color: transparent;
        }
        .subtitle {
            font-size: 0.9rem;
            color: #94a3b8;
            margin-bottom: 25px;
        }
        .section-title {
            text-align: left;
            font-size: 0.95rem;
            font-weight: 700;
            color: #6366f1;
            text-transform: uppercase;
            letter-spacing: 0.05em;
            margin: 20px 0 10px 5px;
            border-bottom: 1px solid rgba(99, 102, 241, 0.2);
            padding-bottom: 5px;
        }
        .card {
            background: rgba(255, 255, 255, 0.03);
            border: 1px solid rgba(255, 255, 255, 0.05);
            border-radius: 15px;
            padding: 12px 18px;
            margin-bottom: 10px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            transition: all 0.3s ease;
        }
        .card:hover {
            background: rgba(255, 255, 255, 0.07);
            border-color: rgba(255, 255, 255, 0.1);
        }
        .info {
            text-align: left;
        }
        .name {
            font-weight: 600;
            font-size: 1.05rem;
        }
        .desc {
            font-size: 0.8rem;
            color: #64748b;
            margin-top: 2px;
        }
        .switch {
            position: relative;
            display: inline-block;
            width: 50px;
            height: 28px;
        }
        .switch input { opacity: 0; width: 0; height: 0; }
        .slider {
            position: absolute;
            cursor: pointer;
            top: 0; left: 0; right: 0; bottom: 0;
            background-color: #334155;
            transition: .4s;
            border-radius: 34px;
        }
        .slider:before {
            position: absolute;
            content: "";
            height: 20px; width: 20px;
            left: 4px; bottom: 4px;
            background-color: white;
            transition: .4s;
            border-radius: 50%;
        }
        input:checked + .slider {
            background: linear-gradient(to right, #0ea5e9, #6366f1);
            box-shadow: 0 0 10px rgba(99, 102, 241, 0.5);
        }
        input:checked + .slider:before {
            transform: translateX(22px);
        }
        .status-dot {
            display: inline-block;
            width: 8px;
            height: 8px;
            background-color: #10b981;
            border-radius: 50%;
            margin-right: 5px;
            box-shadow: 0 0 8px #10b981;
        }
        .footer {
            margin-top: 25px;
            font-size: 0.75rem;
            color: #475569;
        }
    </style>
</head>
<body>
    <div class="container">
        <h1>Smart Home Dashboard</h1>
        <div class="subtitle"><span class="status-dot"></span>Access Point Connected</div>
        
        <!-- LIGHTING SECTION -->
        <div class="section-title">Lighting</div>
        
        <div class="card">
            <div class="info">
                <div class="name">Hall</div>
                <div class="desc">GPIO 2 &bull; 4 LEDs</div>
            </div>
            <label class="switch">
                <input type="checkbox" id="btn-hall" onchange="toggleDevice('hall')">
                <span class="slider"></span>
            </label>
        </div>

        <div class="card">
            <div class="info">
                <div class="name">Bedroom 1</div>
                <div class="desc">GPIO 4 &bull; 2 LEDs</div>
            </div>
            <label class="switch">
                <input type="checkbox" id="btn-bed1" onchange="toggleDevice('bed1')">
                <span class="slider"></span>
            </label>
        </div>

        <div class="card">
            <div class="info">
                <div class="name">Bedroom 2</div>
                <div class="desc">GPIO 5 &bull; 2 LEDs</div>
            </div>
            <label class="switch">
                <input type="checkbox" id="btn-bed2" onchange="toggleDevice('bed2')">
                <span class="slider"></span>
            </label>
        </div>

        <!-- CLIMATE SECTION -->
        <div class="section-title">Climate / Fans</div>

        <div class="card">
            <div class="info">
                <div class="name">Fan 1</div>
                <div class="desc">GPIO 13/14 &bull; L298N IN1/2</div>
            </div>
            <label class="switch">
                <input type="checkbox" id="btn-fan1" onchange="toggleDevice('fan1')">
                <span class="slider"></span>
            </label>
        </div>

        <div class="card">
            <div class="info">
                <div class="name">Fan 2</div>
                <div class="desc">GPIO 21/22 &bull; L298N IN3/4</div>
            </div>
            <label class="switch">
                <input type="checkbox" id="btn-fan2" onchange="toggleDevice('fan2')">
                <span class="slider"></span>
            </label>
        </div>

        <div class="footer">ESP32 Server Port 80 &bull; Local AP Mode</div>
    </div>

    <script>
        function toggleDevice(device) {
            const isChecked = document.getElementById('btn-' + device).checked;
            const val = isChecked ? '1' : '0';
            fetch('/toggle?device=' + device + '&state=' + val)
                .catch(err => console.error('Error toggling device:', err));
        }

        // Initialize UI status
        window.onload = function() {
            fetch('/status')
                .then(r => r.json())
                .then(data => {
                    for (const [device, state] of Object.entries(data)) {
                        const btn = document.getElementById('btn-' + device);
                        if (btn) btn.checked = (state === 1);
                    }
                })
                .catch(err => console.error('Error fetching initial status:', err));
        };
    </script>
</body>
</html>
"""

# Bind to socket port 80
addr = socket.getaddrinfo('0.0.0.0', 80)[0][-1]
s = socket.socket()
s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
s.bind(addr)
s.listen(5)

print("Web server running on port 80...")

while True:
    try:
        cl, addr_client = s.accept()
        request = cl.recv(1024).decode('utf-8')
        
        # Simple routing
        if 'GET /toggle' in request:
            try:
                query = request.split(' ')[1]
                params = query.split('?')[1].split('&')
                device = None
                state = None
                for p in params:
                    k, v = p.split('=')
                    if k == 'device': device = v
                    elif k == 'state': state = v
                
                # Device action mapping
                if device == 'hall' and 'hall' in pins:
                    pins['hall'].value(1 if state == '1' else 0)
                elif device == 'bed1' and 'bed1' in pins:
                    pins['bed1'].value(1 if state == '1' else 0)
                elif device == 'bed2' and 'bed2' in pins:
                    pins['bed2'].value(1 if state == '1' else 0)
                elif device == 'fan1':
                    if state == '1':
                        pins['f1_a'].on()
                        pins['f1_b'].off()
                    else:
                        pins['f1_a'].off()
                        pins['f1_b'].off()
                elif device == 'fan2':
                    if state == '1':
                        pins['f2_a'].on()
                        pins['f2_b'].off()
                    else:
                        pins['f2_a'].off()
                        pins['f2_b'].off()
            except Exception as ex:
                print("Error parsing toggle:", ex)
                
            cl.send('HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nConnection: close\r\n\r\nOK')
            cl.close()
            
        elif 'GET /status' in request:
            # Aggregate UI state values
            status = {
                'hall': pins['hall'].value(),
                'bed1': pins['bed1'].value(),
                'bed2': pins['bed2'].value(),
                'fan1': pins['f1_a'].value(),
                'fan2': pins['f2_a'].value()
            }
            response = json.dumps(status)
            cl.send('HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nConnection: close\r\n\r\n' + response)
            cl.close()
            
        else:
            cl.send('HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nConnection: close\r\n\r\n' + html)
            cl.close()
            
    except Exception as e:
        print("Server error:", e)
        try:
            cl.close()
        except:
            pass
