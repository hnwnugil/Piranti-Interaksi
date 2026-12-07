// Arduino Uno + ADXL345 (I2C). Kabel: VCC->3.3V, GND->GND, SDA->A4, SCL->A5, CS->3.3V, SDO->GND (alamat 0x53)
// Output serial 115200: "x,y,z\n" dalam satuan g. Kalau sensor tidak terdeteksi: "ERR ADXL345".
#include <Wire.h>

const byte ADXL = 0x53;

void writeReg(byte reg, byte val) {
  Wire.beginTransmission(ADXL); Wire.write(reg); Wire.write(val); Wire.endTransmission();
}

byte readReg(byte reg) {
  Wire.beginTransmission(ADXL); Wire.write(reg); Wire.endTransmission(false);
  Wire.requestFrom(ADXL, (byte)1);
  return Wire.available() ? Wire.read() : 0;
}

void setup() {
  Serial.begin(115200);
  Wire.begin();
  writeReg(0x31, 0x08); // DATA_FORMAT: full resolution, +-2g (3.9 mg/LSB)
  writeReg(0x2D, 0x08); // POWER_CTL: mode measure
}

void loop() {
  if (readReg(0x00) != 0xE5) { // DEVID ADXL345 selalu 0xE5
    Serial.println("ERR ADXL345");
    delay(500);
    setup();
    return;
  }
  Wire.beginTransmission(ADXL); Wire.write(0x32); Wire.endTransmission(false);
  Wire.requestFrom(ADXL, (byte)6);
  int16_t v[3];
  for (byte i = 0; i < 3; i++) v[i] = Wire.read() | (Wire.read() << 8);
  Serial.print(v[0] * 0.0039, 3); Serial.print(',');
  Serial.print(v[1] * 0.0039, 3); Serial.print(',');
  Serial.println(v[2] * 0.0039, 3);
  delay(20); // ~50 Hz
}
