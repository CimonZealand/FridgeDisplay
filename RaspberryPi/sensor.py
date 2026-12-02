from sense_hat import SenseHat
from pathlib import Path
import requests
import time

sense = SenseHat()

API_URL = "https://fridgeaid-csdahrcgdxg3eycv.germanywestcentral-01.azurewebsites.net/api/Measurements"

TOKEN_URL = API_URL.rsplit("/", 1)[0] + "/device-token"
RENEW_AFTER = 24 * 60 * 60

secret_path = Path.home() / ".config" / "fridgeaid" / "device-secret"
device_secret = secret_path.read_text(encoding="utf-8").strip()


def request_device_token():
    response = requests.post(
        TOKEN_URL,
        headers={"X-Device-Secret": device_secret},
        timeout=10,
        allow_redirects=False,
    )
    response.raise_for_status()

    if response.status_code != 200:
        raise requests.RequestException("Uventet svar fra token-endpointet")

    token_data = response.json()
    return token_data["access_token"], token_data["expires_in"]


device_token = None
renew_at = 0.0
expires_at = 0.0

while True:
    try:
        now = time.monotonic()
        if device_token is None or now >= renew_at:
            try:
                new_token, lifetime = request_device_token()
            except requests.RequestException:
                if device_token is None or now >= expires_at:
                    raise
            else:
                device_token = new_token
                renew_at = now + min(RENEW_AFTER, max(1, lifetime - 60))
                expires_at = now + lifetime
        
        temperature = sense.get_temperature()
        humidity = sense.get_humidity()

        payload = {
            "temperature": round(temperature, 1),
            "humidity": round(humidity, 1)
        }

        response = requests.post(
            API_URL,
            json=payload,
            headers={"Authorization": f"Bearer {device_token}"},
            timeout=10,
        )
        if response.status_code == 401:
            device_token = None

        response.raise_for_status()
        

        print(f"Temperatur: {temperature:.1f} C | Luftfugtighed: {humidity:.1f} % | Status: {response.status_code}")

    except Exception as e:
        print(f"Fejl: {e}")

    time.sleep(60) # Vent i 60 sekunder, før næste måling