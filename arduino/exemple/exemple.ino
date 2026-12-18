// Exemple simple à utiliser avec l'application hc05-pilote.
// Il suffit d'une Arduino Nano et d'un HC-05, sans moteur :
// la LED de la carte montre si le robot "roule".
//
// Câblage : HC-05 TXD -> D10, HC-05 RXD <- D11 (pont diviseur 1k / 2k)

#include <SoftwareSerial.h>

SoftwareSerial bluetooth(10, 11);

String commande = "";
String etat = "STOP";
int vitesseManuelle = 50;
int vitesseBoost = 80;
bool boost = false;

void setup() {
  pinMode(LED_BUILTIN, OUTPUT);
  bluetooth.begin(9600);
}

void loop() {
  while (bluetooth.available()) {
    char c = bluetooth.read();

    if (c == '\n') {
      commande.trim();
      commande.toLowerCase();
      executer(commande);
      commande = "";
    } else if (commande.length() < 20) {
      commande += c;
    }
  }

  digitalWrite(LED_BUILTIN, etat == "STOP" ? LOW : HIGH);
}

void executer(String cmd) {
  if (cmd == "avant" || cmd == "gauche" || cmd == "droite") {
    etat = "CONTROL";
  } else if (cmd == "stop") {
    etat = "STOP";
  } else if (cmd == "boost") {
    boost = !boost;
  } else if (cmd == "plusmanual") {
    vitesseManuelle = min(vitesseManuelle + 1, 100);
  } else if (cmd == "minusmanual") {
    vitesseManuelle = max(vitesseManuelle - 1, 0);
  } else if (cmd == "addboost") {
    vitesseBoost = min(vitesseBoost + 1, 100);
  } else if (cmd == "minusboost") {
    vitesseBoost = max(vitesseBoost - 1, 0);
  } else if (cmd == "data") {
    envoyerTelemetrie();
  }
}

// Envoie une ligne JSON, affichée dans le panneau "Télémétrie du robot".
void envoyerTelemetrie() {
  bluetooth.print("{\"state\":\"");
  bluetooth.print(etat);
  bluetooth.print("\",\"manual_speed\":");
  bluetooth.print(vitesseManuelle);
  bluetooth.print(",\"boost_speed\":");
  bluetooth.print(vitesseBoost);
  bluetooth.print(",\"boost\":");
  bluetooth.print(boost ? "true" : "false");
  bluetooth.println("}");
}
