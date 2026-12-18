// Robot 2 moteurs : Arduino Nano + HC-05 + pont en H type L298N
// Va avec l'application hc05-pilote (touches par defaut) :
//   Z -> AVANT   Q -> GAUCHE   S -> ARRIERE   D -> DROITE
//   relachement -> STOP          Espace -> STOP
//
// ADAPTE LES BROCHES A TON MONTAGE !
//
// Cablage HC-05 :
//   HC-05 TXD -> D10       HC-05 RXD <- D11 via pont diviseur (1k / 2k), entree en 3,3 V
//   HC-05 VCC -> 5V        HC-05 GND -> GND
// Cablage L298N (exemple) :
//   ENA -> D3 (PWM)   IN1 -> D4   IN2 -> D5      moteur gauche
//   ENB -> D9 (PWM)   IN3 -> D6   IN4 -> D7      moteur droit
//   GND du L298N relie au GND de la Nano !

#include <SoftwareSerial.h>

SoftwareSerial bt(10, 11);  // RX, TX

const int ENA = 3, IN1 = 4, IN2 = 5;   // moteur gauche
const int ENB = 9, IN3 = 6, IN4 = 7;   // moteur droit

int vitesse = 200;   // 0..255

String ligne;

void setup() {
  pinMode(ENA, OUTPUT); pinMode(IN1, OUTPUT); pinMode(IN2, OUTPUT);
  pinMode(ENB, OUTPUT); pinMode(IN3, OUTPUT); pinMode(IN4, OUTPUT);
  pinMode(LED_BUILTIN, OUTPUT);
  arret();

  Serial.begin(9600);   // debug USB
  bt.begin(9600);       // vitesse par defaut du HC-05
  Serial.println("Robot pret");
}

void loop() {
  while (bt.available()) {
    char c = bt.read();
    if (c == '\r') continue;
    if (c == '\n') {
      executer(ligne);
      ligne = "";
    } else if (ligne.length() < 32) {
      ligne += c;
    }
  }
}

// --- Commandes -----------------------------------------------------------
void executer(String cmd) {
  cmd.trim();
  cmd.toUpperCase();
  if (cmd.length() == 0) return;
  Serial.println(cmd);

  if      (cmd == "AVANT")   moteurs( vitesse,  vitesse);
  else if (cmd == "ARRIERE") moteurs(-vitesse, -vitesse);
  else if (cmd == "GAUCHE")  moteurs(-vitesse,  vitesse);   // rotation sur place
  else if (cmd == "DROITE")  moteurs( vitesse, -vitesse);
  else if (cmd == "STOP")    arret();
  else if (cmd.startsWith("V")) {                            // ex. "V150" : change la vitesse
    vitesse = constrain(cmd.substring(1).toInt(), 0, 255);
    bt.print("Vitesse "); bt.println(vitesse);
    return;
  }
  else {
    bt.print("Commande inconnue : "); bt.println(cmd);
    return;
  }
  bt.println(cmd);   // accuse de reception, visible dans le journal de l'appli
}

// --- Moteurs -------------------------------------------------------------
// g, d : -255 (arriere) .. 255 (avant)
void moteurs(int g, int d) {
  digitalWrite(LED_BUILTIN, HIGH);
  digitalWrite(IN1, g >= 0 ? HIGH : LOW);
  digitalWrite(IN2, g >= 0 ? LOW : HIGH);
  analogWrite(ENA, abs(g));
  digitalWrite(IN3, d >= 0 ? HIGH : LOW);
  digitalWrite(IN4, d >= 0 ? LOW : HIGH);
  analogWrite(ENB, abs(d));
}

void arret() {
  digitalWrite(LED_BUILTIN, LOW);
  analogWrite(ENA, 0);
  analogWrite(ENB, 0);
  digitalWrite(IN1, LOW); digitalWrite(IN2, LOW);
  digitalWrite(IN3, LOW); digitalWrite(IN4, LOW);
}
