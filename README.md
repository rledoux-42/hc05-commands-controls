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
  - L'appli ne peut pas lire la vitesse de l'Arduino : elle mémorise la dernière valeur envoyée. Après un redémarrage de l'Arduino, cliquez sur **Recaler**, qui descend la vitesse à 0 puis la remonte à la valeur du curseur.
- **Journal** : `>` envoyé, `<` reçu. On peut aussi envoyer du texte libre en bas de la fenêtre.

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
delai_vitesse_ms=20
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

- [`arduino/hc05_nano`](arduino/hc05_nano/hc05_nano.ino) : test simple. `ON` / `OFF` allument ou éteignent la LED D13, et tout autre texte est renvoyé en écho.
- [`arduino/hc05_robot`](arduino/hc05_robot/hc05_robot.ino) : robot 2 moteurs avec pont en H type L298N (`AVANT`, `ARRIERE`, `GAUCHE`, `DROITE`, `STOP`). Adaptez les broches à votre montage.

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
