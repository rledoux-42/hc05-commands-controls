// Sketch de test : Arduino Nano + HC-05
//
// Cablage :
//   HC-05 VCC -> 5V        HC-05 GND -> GND
//   HC-05 TXD -> D10 (RX logiciel du Nano)
//   HC-05 RXD <- D11 (TX logiciel du Nano) via pont diviseur
//                (ex. 1k entre D11 et RXD, 2k entre RXD et GND)
//                car l'entree RXD du HC-05 est en 3,3 V.
//
// Commandes recues (terminees par un retour a la ligne) :
//   ON  -> allume la LED D13      OFF -> eteint la LED
//   tout autre texte est renvoye en echo.

#include <SoftwareSerial.h>

SoftwareSerial bt(10, 11);  // RX, TX
String ligne;

void setup() {
  pinMode(LED_BUILTIN, OUTPUT);
  Serial.begin(9600);  // moniteur serie USB (debug)
  bt.begin(9600);      // vitesse par defaut du HC-05 en mode donnees
  Serial.println("Nano prete, en attente du Bluetooth...");
}

void loop() {
  while (bt.available()) {
    char c = bt.read();
    if (c == '\r') continue;
    if (c == '\n') {
      traiter(ligne);
      ligne = "";
    } else if (ligne.length() < 64) {
      ligne += c;
    }
  }
}

void traiter(String cmd) {
  cmd.trim();
  if (cmd.length() == 0) return;

  Serial.print("Recu : ");
  Serial.println(cmd);

  if (cmd.equalsIgnoreCase("ON")) {
    digitalWrite(LED_BUILTIN, HIGH);
    bt.println("LED allumee");
  } else if (cmd.equalsIgnoreCase("OFF")) {
    digitalWrite(LED_BUILTIN, LOW);
    bt.println("LED eteinte");
  } else {
    bt.print("Echo : ");
    bt.println(cmd);
  }
}
