#include <WiFi.h>
#include <WebServer.h>
#include <ESP32Servo.h>

// Isi kredensial Wi-Fi sebelum mengunggah firmware.
const char* WIFI_SSID = "GANTI_DENGAN_SSID_WIFI";
const char* WIFI_PASSWORD = "GANTI_DENGAN_PASSWORD_WIFI";

// Panduan wiring breadboard mini 400 titik:
// 1. Sambungkan GND ESP32 ke rel ground breadboard dan ground catu daya servo.
// 2. HC-SR04: VCC ke VIN/5V, GND ke ground, Trig ke GPIO 5.
//    Echo adalah 5V: gunakan pembagi tegangan (mis. 1k dari Echo ke GPIO 18,
//    2k dari GPIO 18 ke GND) agar tegangan GPIO ESP32 menjadi sekitar 3.3V.
// 3. Buzzer pasif: kendalikan melalui transistor NPN (basis melalui resistor
//    1k dari GPIO 12, emitor ke GND, buzzer antara 5V dan kolektor). Tambahkan
//    pulldown 10k basis-ke-GND. GPIO12 adalah pin strapping; rangkaian jangan
//    menariknya HIGH saat boot.
// 4. SG90: Signal ke GPIO 13, VCC ke VIN/5V atau catu 5V eksternal ter-regulasi,
//    GND ke ground. Untuk menghindari reset ESP32, gunakan catu 5V terpisah
//    yang memadai untuk servo dan satukan ground-nya dengan GND ESP32.
// 5. Breadboard mini 400 titik sering tidak memiliki rel daya panjang; pastikan
//    rel yang terputus di tengah dijumper. Jangan masukkan 5V ke GPIO ESP32.
// Library Arduino tambahan: ESP32Servo. Serial USB memakai CP2102 pada 115200 bps.

const int PIN_TRIG = 5;
const int PIN_ECHO = 18;
const int PIN_BUZZER = 12;
const int PIN_SERVO = 13;
const float TINGGI_TONG_CM = 50.0f;
const float JARAK_PENUH_CM = 5.0f;
const int BATAS_PENUH_PERSEN = 85;
const unsigned long INTERVAL_SENSOR_MS = 1000;
const unsigned long INTERVAL_BEEP_MS = 5000;

WebServer server(80);
Servo servoTutup;
float jarakCm = -1.0f;
int persen = 0;
bool kunciTerkunci = false;
bool modeOtomatis = true;
unsigned long pembacaanTerakhir = 0;
unsigned long beepTerakhir = 0;
unsigned long dataSerialTerakhir = 0;
String ipTerdahulu;

const char* statusKunci() { return kunciTerkunci ? "LOCKED" : "UNLOCKED"; }
const char* statusMode() { return modeOtomatis ? "AUTO" : "MANUAL"; }

void aturKunci(bool terkunci) {
  if (kunciTerkunci == terkunci) return;
  kunciTerkunci = terkunci;
  servoTutup.write(terkunci ? 90 : 0);
}

void prosesPerintah(String perintah) {
  perintah.trim();
  perintah.toUpperCase();
  if (perintah == "LOCK") {
	modeOtomatis = false;
	aturKunci(true);
  } else if (perintah == "UNLOCK") {
	modeOtomatis = false;
	aturKunci(false);
  } else if (perintah == "AUTO") {
	modeOtomatis = true;
	aturKunci(persen >= BATAS_PENUH_PERSEN);
  } else if (perintah == "BEEP") {
	tone(PIN_BUZZER, 2000, 300);
  }
}

void bacaSensor() {
  digitalWrite(PIN_TRIG, LOW);
  delayMicroseconds(3);
  digitalWrite(PIN_TRIG, HIGH);
  delayMicroseconds(10);
  digitalWrite(PIN_TRIG, LOW);
  unsigned long durasi = pulseIn(PIN_ECHO, HIGH, 30000UL);
  if (durasi == 0) {
	jarakCm = -1.0f;
	return;
  }
  float jarakBaru = durasi * 0.0343f / 2.0f;
  if (jarakBaru < 0.0f || jarakBaru > TINGGI_TONG_CM + 5.0f) {
	jarakCm = -1.0f;
	return;
  }
  jarakCm = jarakBaru;
  float persenBaru = (TINGGI_TONG_CM - jarakCm) * 100.0f /
					 (TINGGI_TONG_CM - JARAK_PENUH_CM);
  persen = constrain((int)roundf(persenBaru), 0, 100);

  if (modeOtomatis) aturKunci(persen >= BATAS_PENUH_PERSEN);
  if (persen >= BATAS_PENUH_PERSEN && millis() - beepTerakhir >= INTERVAL_BEEP_MS) {
	tone(PIN_BUZZER, 2000, 250);
	beepTerakhir = millis();
  }
}

String statusJson() {
  String json = "{\"persen\":" + String(persen);
  json += ",\"jarak\":" + String(jarakCm, 1);
  json += ",\"kunci\":\"" + String(statusKunci()) + "\"";
  json += ",\"mode\":\"" + String(statusMode()) + "\"";
  json += ",\"ip\":\"" + WiFi.localIP().toString() + "\"}";
  return json;
}

void kirimStatus() {
  server.sendHeader("Access-Control-Allow-Origin", "*");
  server.send(200, "application/json", statusJson());
}

void kirimPerintah() {
  if (!server.hasArg("action")) {
	server.send(400, "application/json", "{\"error\":\"parameter action wajib\"}");
	return;
  }
  String action = server.arg("action");
  action.toUpperCase();
  if (action != "LOCK" && action != "UNLOCK" && action != "AUTO" && action != "BEEP") {
	server.send(400, "application/json", "{\"error\":\"perintah tidak dikenal\"}");
	return;
  }
  prosesPerintah(action);
  kirimStatus();
}

void prosesSerial() {
  static String baris;
  while (Serial.available() > 0) {
	char c = (char)Serial.read();
	if (c == '\n' || c == '\r') {
	  if (baris.startsWith("CMD:")) prosesPerintah(baris.substring(4));
	  baris = "";
	} else if (baris.length() < 80) {
	  baris += c;
	} else {
	  baris = "";
	}
  }
}

void kirimDataSerial() {
  Serial.print("DATA|PERSEN="); Serial.print(persen);
  Serial.print("|JARAK="); Serial.print(jarakCm, 1);
  Serial.print("|KUNCI="); Serial.print(statusKunci());
  Serial.print("|MODE="); Serial.println(statusMode());
  if (WiFi.status() == WL_CONNECTED) {
	String ipSekarang = WiFi.localIP().toString();
	if (ipSekarang != ipTerdahulu) {
	  Serial.print("WIFI_IP="); Serial.println(ipSekarang);
	  ipTerdahulu = ipSekarang;
	}
  }
}

void setup() {
  Serial.begin(115200);
  pinMode(PIN_TRIG, OUTPUT);
  pinMode(PIN_ECHO, INPUT);
  pinMode(PIN_BUZZER, OUTPUT);
  digitalWrite(PIN_TRIG, LOW);
  servoTutup.setPeriodHertz(50);
  servoTutup.attach(PIN_SERVO, 500, 2400);
  servoTutup.write(0);

  WiFi.mode(WIFI_STA);
  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
  server.on("/status", HTTP_GET, kirimStatus);
  server.on("/cmd", HTTP_GET, kirimPerintah);
  server.onNotFound([]() { server.send(404, "text/plain", "Not Found"); });
  server.begin();
  Serial.println("ESP32 SmartTrashBin siap; serial 115200 bps");
}

void loop() {
  server.handleClient();
  prosesSerial();
  unsigned long sekarang = millis();
  if (sekarang - pembacaanTerakhir >= INTERVAL_SENSOR_MS) {
	pembacaanTerakhir = sekarang;
	bacaSensor();
	kirimDataSerial();
  }
  if (WiFi.status() != WL_CONNECTED) {
	static unsigned long cobaWiFiTerakhir = 0;
	if (sekarang - cobaWiFiTerakhir >= 10000UL) {
	  cobaWiFiTerakhir = sekarang;
	  WiFi.disconnect();
	  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
	}
  }
}
