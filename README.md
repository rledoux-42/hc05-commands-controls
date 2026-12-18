<p align="center"><img src="pilote/logo.png" width="128" alt="Logo HC-05 Pilote"></p>

# HC-05 Commandes & Contrôles

Outils Windows pour piloter un robot **Arduino (Nano) + module Bluetooth HC-05** depuis le PC :

- **`hc05`** : petit terminal en ligne de commande pour envoyer du texte au HC-05 ;
- **`hc05-pilote`** : application qui pilote le robot **au clavier, comme dans un jeu** (ZQSD), avec des touches configurables et des curseurs de vitesse.

Rien à installer : tout utilise PowerShell et le compilateur C# fournis avec Windows (.NET Framework 4).

## Installation

```
git clone https://github.com/rledoux-42/hc05-commands-controls.git
cd hc05-commands-controls
install.bat
```

`install.bat` compile l'application, copie les outils dans `%USERPROFILE%\outils\hc05` et ajoute ce dossier au PATH de l'utilisateur.
Ouvrez ensuite une **nouvelle** fenêtre cmd pour pouvoir taper `hc05` ou `hc05-pilote` de n'importe où.

Options : `install.bat -Dossier D:\mes-outils\hc05` (autre dossier), `install.bat -SansPath` (ne touche pas au PATH).

## Avant de commencer : appairer le HC-05

1. Alimentez le HC-05 (sa LED clignote vite).
2. Windows → Paramètres → Bluetooth → Ajouter un appareil → `HC-05`, code **1234** (ou 0000).
3. Windows crée **deux ports COM** (par exemple COM4 et COM5). Un seul sert à envoyer, le port « sortant » : si l'un ne s'ouvre pas, essayez l'autre.

## `hc05` : terminal en ligne de commande

```
hc05                      choix du port, puis mode interactif
hc05 COM5                 mode interactif sur COM5 (/q ou Ctrl+C pour quitter)
hc05 COM5 "ON"            envoie "ON" une fois, affiche la réponse et quitte
hc05 COM5 -Baud 38400     autre vitesse (le HC-05 est à 9600 par défaut)
hc05 COM5 -Fin CRLF       fin de ligne envoyée : LF (défaut), CRLF, CR ou AUCUN
```

## `hc05-pilote` : pilotage au clavier

- **Connexion** : choisissez le port et la vitesse, puis cliquez sur *Connecter*.
- **Mode contrôle** : cliquez sur la zone sombre (ou sur *Activer le mode contrôle*). Chaque touche envoie sa commande **dès l'appui**, sans Entrée, et une autre commande **au relâchement** (par exemple `STOP`).
  - Si une autre touche est encore tenue au relâchement, sa commande est renvoyée (tenir Z, appuyer puis lâcher D → le robot repart en `AVANT`).
  - **Échap** ou le passage à une autre fenêtre quittent le mode contrôle et envoient le `STOP` des touches tenues.
- **Touches** : tableau de droite. Double-clic sur une touche puis appui sur la nouvelle touche pour la changer ; clic dans une commande pour la modifier. Toutes les touches sont possibles (flèches, Espace, Maj, chiffres…).
- **Vitesses** : deux curseurs de 0 à 100, *Vitesse manuelle* et *Vitesse boost*. Ils envoient des commandes « +1 / −1 » (`plusmanual` / `minusmanual`, `addboost` / `minusboost`) autant de fois que nécessaire, une toutes les 20 ms. On peut les régler à la souris ou à la molette sans quitter le mode contrôle.
  - Si le robot envoie sa télémétrie (voir plus bas), les curseurs prennent les vraies vitesses du robot à la connexion, et l'appli corrige toute seule un écart (commande perdue, Arduino redémarré).
  - Sans télémétrie, l'appli mémorise la dernière valeur envoyée. Après un redémarrage de l'Arduino, cliquez sur **Recaler**, qui descend la vitesse à 0 puis la remonte à la valeur du curseur.
- **Télémétrie** : chaque ligne reçue qui commence par `{` est lue comme une trame JSON plate, par exemple `{"state":"FOLLOW","side":31,"manual_speed":50,...}`. Elle s'affiche dans le panneau *Télémétrie du robot* : état en couleur, valeurs, et « Plus de trame depuis… » si le flux s'arrête. Les trames ne vont pas dans le journal, sauf si la case *Afficher aussi la télémétrie* est cochée. Les champs `manual_speed` et `boost_speed` servent à synchroniser les curseurs.
  - Quand personne ne pilote, l'appli demande une trame avec la commande `data` (une par seconde) et n'envoie rien d'autre tant que la réponse n'est pas arrivée : avec SoftwareSerial, le robot ne sait pas recevoir pendant qu'il émet. Si le robot envoie sa télémétrie tout seul, l'appli s'en aperçoit et ne la demande plus.
  - Si les données reçues sont illisibles, le journal l'indique : c'est presque toujours une vitesse différente entre le sketch (`begin(...)`) et le HC-05.
- **Journal** : `>` envoyé, `<` reçu. On peut aussi envoyer du texte libre en bas de la fenêtre.
- **Essai sans robot** : `hc05-pilote --demo` simule une télémétrie, avec quelques trames abîmées exprès.

### Réglages

Ils sont enregistrés automatiquement dans `hc05_pilote.cfg`, à côté de l'exe. Le fichier se modifie aussi à la main :

```
port=COM5
vitesse=9600
fin=LF
vitesse_manuelle=50
cmd_manuelle_plus=plusmanual
cmd_manuelle_moins=minusmanual
vitesse_boost=50
cmd_boost_plus=addboost
cmd_boost_moins=minusboost
delai_vitesse_ms=40
touche=Z|AVANT|STOP
touche=Space|STOP|
```

Format d'une touche : `touche=NomDeTouche|commande à l'appui|commande au relâchement`.

## Côté Arduino

Chaque commande est envoyée en texte, terminée par un retour à la ligne (`\n` par défaut). Côté Arduino, il suffit de lire les caractères jusqu'au `\n` puis de comparer la ligne reçue.

Câblage du HC-05 sur une Nano :

| HC-05 | Nano |
|---|---|
| VCC | 5V |
| GND | GND |
| TXD | D10 (RX de SoftwareSerial) |
| RXD | D11 (TX de SoftwareSerial) **via un pont diviseur** (1 kΩ / 2 kΩ) : l'entrée RXD est en 3,3 V |

N'utilisez pas D0/D1 : ce sont les broches de l'USB.

Exemples fournis :

- [`arduino/exemple`](arduino/exemple/exemple.ino) : pour commencer. Il suffit d'une Nano et d'un HC-05, sans moteur. Il comprend les commandes de l'appli (`avant`, `stop`, vitesses…), allume la LED quand le robot « roule », et répond à `data` par une trame JSON qui remplit le panneau de télémétrie et les curseurs de vitesse.
- [`arduino/hc05_nano`](arduino/hc05_nano/hc05_nano.ino) : test simple. `ON` / `OFF` allument ou éteignent la LED D13, et tout autre texte est renvoyé en écho.
- [`arduino/hc05_robot`](arduino/hc05_robot/hc05_robot.ino) : robot 2 moteurs avec pont en H type L298N (`AVANT`, `ARRIERE`, `GAUCHE`, `DROITE`, `STOP`). Adaptez les broches à votre montage.

### Rien ne passe : vitesse du HC-05

La vitesse choisie dans l'appli ne compte pas pour un port Bluetooth. Celle qui compte est la vitesse entre le HC-05 et l'Arduino : elle est fixée dans le HC-05 (9600 d'usine en mode données ; 38400 n'est que la vitesse du mode AT) et doit être la même dans `bluetooth.begin(...)`. Sinon les commandes sont ignorées et la réception est illisible.

### Servo qui vibre avec SoftwareSerial

Si le HC-05 est branché avec **SoftwareSerial** et que le robot a un **servo** : SoftwareSerial coupe les interruptions pendant chaque octet (environ 260 µs à 38400 bauds). Si cela tombe au moment où la bibliothèque Servo doit terminer l'impulsion, l'impulsion s'allonge et le servo bouge d'environ 20°. Une télémétrie régulière fait donc vibrer le servo en permanence.

Remèdes, du plus simple au plus robuste :

0. Le plus simple : générer l'impulsion du servo (broche D9 = OC1A) avec le **PWM matériel du Timer1** au lieu de la bibliothèque Servo. Elle ne dépend plus d'aucune interruption et ne bouge plus, quoi que fasse SoftwareSerial.
1. Avec la bibliothèque Servo : n'envoyer les octets que **hors de la fin d'impulsion** : le Timer1 de la bibliothèque Servo repart de 0 au début de chaque période de 20 ms, et l'impulsion dure au plus 2,4 ms. On attend donc `TCNT1 >= 5200` (2,6 ms) avant chaque octet.
2. Envoyer la télémétrie **petit à petit pendant le temps libre de la boucle**, au lieu d'un bloc bloquant.
3. Traiter **toutes** les commandes reçues à chaque tour de boucle, sinon le tampon de 64 octets de SoftwareSerial déborde.
4. Le plus robuste : brancher le HC-05 sur le **port série matériel** (D0/D1). Il ne bloque pas les interruptions et peut recevoir pendant qu'il émet. SoftwareSerial, lui, abîme les commandes qui arrivent pendant un envoi.

## Compiler soi-même

```
pilote\build.bat
```

Le logo (`pilote/logo.ico`, `pilote/logo.png`) est dessiné par `pilote/creer-logo.ps1`. `build.bat` le régénère s'il manque.

## Dépannage

| Problème | Piste |
|---|---|
| « Impossible d'ouvrir COMx » | Le moniteur série de l'IDE Arduino utilise-t-il le port ? Le HC-05 est-il alimenté ? Essayez l'autre port (COM4 ↔ COM5). |
| La connexion prend quelques secondes | C'est normal : la liaison Bluetooth s'établit à l'ouverture du port. |
| Le robot ne réagit pas | Même vitesse des deux côtés (9600) ? Fin de ligne attendue par le sketch (LF / CRLF) ? Regardez le journal. |
| `hc05` introuvable | Ouvrez une **nouvelle** fenêtre cmd après l'installation. |
