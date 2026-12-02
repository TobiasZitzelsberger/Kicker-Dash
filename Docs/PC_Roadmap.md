# Kicker Dash – PC-Umbau: Vorschläge & Roadmap

Ziel: Kicker Dash vom mobilen Touch-Prototyp zu einem PC-Arcade-Tischkicker umbauen, der mit Maus/Tastatur und Controller spielbar ist. Fähigkeiten (Abilities) sollen den Arcade-Charakter liefern, Steuerung und Ballgefühl sollen trotzdem realistisch bleiben.

Dieses Dokument enthält, was mir im Code aufgefallen ist, was der erste PR (`feature/pc-controls-and-abilities`) bereits umsetzt und was ich als Nächstes vorschlage.

---

## Stand

| PR | Inhalt |
|---|---|
| #3 | PC-Steuerung (Maus/Tastatur, Controller), erste drei Abilities, PC-Fixes |
| #4 | Kontaktmodell (Winkel, Annehmen, Pinnen), Abilities-Ausbau (Loadout, KI, Touch, Glow, Multiplayer, Bank- und Fake-Shot), Einstellungsmenü mit Tastenbelegung, Controller-Navigation in allen Menüs, Aufräumen (MatchScore, KI-Basisklasse, toter Code) |

Offen sind vor allem 3.1 (Schussmodell auf Schwunggeschwindigkeit), 3.4 (Controller-Feinschliff) und 3.5 (Kurbeln), außerdem Release-Themen wie Steam und Build-Pipeline.

**Neu entdeckt beim Zusammenführen der KI:** Die Abfrage „Rotation sperren“ liest die x-Komponente des Quaternions, und die ist bei allen um 180° gedrehten Gegnerstangen immer 0. Ist auch nur *eine* Figur der Stange außer Reichweite, wird die Drehung im selben Physikschritt gesperrt. Die KI schießt deshalb seltener, als der Code vermuten lässt. Das Verhalten ist bewusst unverändert. Mit `Fix Kick Lock` an der KI-Stange lässt sich die Korrektur testen, danach muss die Schwierigkeit neu abgestimmt werden.

---

## 1. Was der erste PR umsetzt

| Bereich | Umsetzung |
|---|---|
| Eingabe | Neues Input System 1.7 („Both“ aktiv, der Touch-Code läuft unverändert weiter). Eine zentrale Eingabeschicht `KickerInput` ersetzt den kopierten Touch-Code in jeder Stange. |
| Stangen | `KickerRodMotor` bewegt die Stangen. Maus, Controller und Tastatur sind wie eine echte Hand begrenzt (max. Dreh- und Schiebegeschwindigkeit). Touch bleibt standardmäßig 1:1 wie bisher. Der Motor misst die Schwunggeschwindigkeit am Kontaktpunkt. |
| Controller | Zwei-Stick-Steuerung analog zur Zwei-Daumen-Touch-Steuerung. Stick X steuert den **Winkel** der Figuren (zum Schießen schnippen, gehalten bleiben die Figuren angehoben), Stick Y steuert die **Schiebegeschwindigkeit**. |
| Maus/Tastatur | Die Maus steuert ohne gedrückte Taste, der Cursor ist im Spiel gesperrt. Im Zweihand-Modus übernimmt WASD bzw. die Pfeiltasten die zweite Hand. |
| Abilities | Power Shot, Spin Shot und Phase Shot mit Energieleiste. Eine Fähigkeit wird scharf geschaltet und löst beim nächsten echten Schuss aus. Dazu kommen Trail, Ballfarbe, kurzer Hit-Stop, Controller-Vibration und ein Platzhalter-HUD. |
| PC-Fixes | Esc öffnet die Pause, statt das Spiel zu beenden. Der Zweitbildschirm wird nur noch auf Wunsch aktiviert. Kamera und Ball-Sound laufen framerate-unabhängig. Beim Pausieren mit Controller ist ein Button vorausgewählt. |

### Belegung

| Aktion | Maus / Tastatur | Controller | Touch |
|---|---|---|---|
| Figuren drehen / schießen | Maus links/rechts · A/D | Stick links/rechts | Wischen links/rechts |
| Stange schieben | Maus hoch/runter · W/S | Stick hoch/runter | Wischen hoch/runter |
| Power Shot | Q · Linksklick | RT | – |
| Spin Shot | E · Rechtsklick | LT | – |
| Phase Shot | Leertaste · Mittelklick | RB / LB | – |
| Pause | Esc | Start | Pause-Button |
| Zurück / Menü schließen | Esc | B | – |
| Ball zurücksetzen | Backspace | Select / View | Reset-Button |

Die Hände sind genauso verteilt wie bisher bei Touch (`Player_Controller`): Im Zweihand-Modus werden die Stangen abwechselnd auf beide Hände verteilt, sodass zwei benachbarte Stangen immer unabhängig steuerbar sind.

- **Controller:** linker Stick = Stangen der linken Hand, rechter Stick = Stangen der rechten Hand.
- **Maus + Tastatur:** Die Maus steuert die Stangen der dominanten Hand (Einstellung Rechts-/Linkshänder), die Tastatur die anderen.
- **Einhand-Modus:** Jedes Gerät steuert alle Stangen.

„Rechts“ verhält sich bei jedem Gerät wie ein Wisch nach rechts. Die Invert-Einstellung wirkt damit überall gleich. Vorher war die Maus im Editor gegenüber Touch invertiert.

---

## 2. Befunde im bestehenden Code

1. **Die Schussstärke hängt nicht von der Schwunggeschwindigkeit ab.** `Ball_Behavior.OnCollisionEnter` addiert bei jeder Kollision eine konstante Kraft (`addedForce`, in den Szenen 650) weg vom Kontaktpunkt. Die Stangen werden zusätzlich per Transform „teleportiert“, ein kinematischer Rigidbody ohne `MovePosition`/`MoveRotation` überträgt deshalb keinen Impuls. Ein langsamer Stupser und ein voller Schuss fühlen sich dadurch ähnlich an. Für das Realismusgefühl ist das der größte Hebel (siehe 3.1).
2. **Esc beendet das Spiel sofort** (`Player_Controller.Update`). Auf dem PC ist das fatal. → behoben, Esc pausiert jetzt.
3. **Ein zweiter Monitor wird automatisch aktiviert** (`Display.displays[1].Activate()`). Auf einem PC mit zwei Monitoren entsteht dadurch ein schwarzes Zweitfenster. → jetzt Option `activateSecondDisplay`, standardmäßig aus.
4. **Kamera framerate-abhängig:** Sie bewegt sich 0,2 Einheiten pro Frame, bei 144 Hz also mehr als doppelt so schnell wie bei 60 Hz. Außerdem bewegen *zwei* Skripte die Kamera: `Camera_Behavior` und `Ball_Behavior`. → jetzt Einheiten pro Sekunde, bei 60 FPS identisch. Vorschlag: nur noch `Camera_Behavior` bewegen lassen (dort dann `followSpeed = 24`).
5. **Ball_Audio zählt Frames** für die Sperrzeit des Aufprall-Sounds. → jetzt zeitbasiert.
6. **Duplizierter Code:** `Kicker_Controls_Left/Right` waren identisch. → zusammengeführt (`KickerControlsBase`). Ebenfalls fast identisch sind `Enemy_AI` und `Enemy_Defense_AI` sowie `Ball_Behavior` und `Challenge_Ball_Behavior`.
7. **Spielende per Textvergleich** (`lScore.text == "5"` in `Player_Controller`, `ServerController`, `ClientController`). Vorschlag: ein `ScoreManager` mit `int`-Ständen, einem `OnGoal`-Event und konfigurierbarem Torlimit. Das ist auch die Grundlage für Comeback-Energie und Statistiken.
8. **Netzwerk:** `Ball_Behavior` sendet jeden Frame eine *reliable* Nachricht mit dem Timer-Text. Besser nur bei Änderung senden.
9. **Toter Code:** `Camera_Behaviior.cs` (Tippfehler-Duplikat mit NavMeshAgent) und `RestartButton_Script.cs` (lädt die nicht existierende „SampleScene“) sind nirgends referenziert und können weg.
10. **KI:** `rb.rotation.x < 0.05f` behandelt eine Quaternion-Komponente wie einen Winkel. Das funktioniert nur zufällig für kleine Winkel. Die Schwierigkeit skaliert nur Geschwindigkeit und Drehmoment, nicht Reaktionszeit oder Fehler.
11. **Der Ball rollt sichtbar nicht,** weil alle Rotationen eingefroren sind (Constraints). Das ist physikalisch sinnvoll, wirkt aber statisch.
12. **Mobile-Pakete** (`com.unity.ads`) sollten für den PC-Build per Plattform oder Scripting Define ausgeklammert werden.

---

## 3. Vorschläge Gameplay & Realismus

### 3.1 Schussmodell auf Schwunggeschwindigkeit umstellen (wichtigster Punkt)
- Der `KickerRodMotor` misst jetzt die Geschwindigkeit der Figur am Kontaktpunkt (`GetPointVelocity`).
- Im PR gibt es dafür einen **experimentellen Schalter**: `BallShotDetector → Swing Speed Shots`. Am Ball im Play Mode einschalten und vergleichen. Ein schneller Schwung gibt dem Ball dann mindestens `swingTransfer × Figurgeschwindigkeit`.
- Nächster Schritt, wenn sich das gut anfühlt: Stangen als kinematische Rigidbodies per `MoveRotation`/`MovePosition` in `FixedUpdate` bewegen, mit Interpolation. Dann überträgt PhysX den Impuls selbst. `addedForce` wird nur noch als kleiner „Arcade-Bumper“ gebraucht oder fällt weg.
- Eine Maximalgeschwindigkeit für den Ball hält das Spiel kontrollierbar.

### 3.2 Seitliche Bewegung beim Schuss
Im echten Tischfußball entsteht der Winkel durch Schieben während des Schusses (Snake, Pull, Push und Bandenschüsse). Die seitliche Stangengeschwindigkeit sollte daher auch ohne Ability einen kleinen Winkel ergeben. Der Spin Shot verstärkt das dann zur Kurve.

### 3.3 Ballkontrolle
- **Annehmen/Stoppen:** Eine Figur, die schräg gehalten wird, bremst den Ball (Dämpfung bei langsamem Kontakt).
- **„Pinnen“:** Hält man den Stick zurück, während der Ball vor der Figur liegt, wird er kurz festgehalten. Das wäre die Basis für kontrollierte Schüsse wie im echten Spiel.

### 3.4 Controller-Feinschliff
- Ansprechkurven und Deadzones einstellbar machen (Werte liegen bereits in `ControlSettings`).
- Optional einen absoluten Schiebe-Modus anbieten (Stick-Position = Stangenposition) für Spieler, die das präziser finden.
- Rumble-Stärke von der Schussstärke abhängig machen.

### 3.5 Kurbeln (360°-Drehungen)
Im echten Spiel ist das verboten. Mit Maus und Touch ist es möglich, mit Controller und Tastatur bewusst nicht. Vorschlag: im Arcade-Modus erlauben, aber Schüsse nach mehr als 360° abschwächen. Für einen „Pro“-Modus ganz sperren.

---

## 4. Vorschläge Abilities

Umgesetzt: **Power Shot**, **Spin Shot** (Ball startet zur Schiebeseite und dreht zurück, also um einen Blocker herum) und **Phase Shot** (der Ball geht durch die Feldspieler, der Torwart blockt weiterhin).

- **Prinzip beibehalten:** Die Fähigkeit wird nur scharf geschaltet. Schießen muss der Spieler selbst (Mindest-Schwunggeschwindigkeit). So bleibt der Skill beim Spieler.
- **Energiequellen erweitern:** Pässe zwischen eigenen Stangen, Paraden, Ballbesitzzeit. Ein Comeback-Bonus bei Gegentoren.
- **Weitere Ideen:**
  - *Magnet:* Ball sicher annehmen.
  - *Wall:* Torwart für 3 s breiter oder schneller.
  - *Focus:* kurze Zeitlupe für die eigene Stange.
  - *Fake:* Ball täuscht eine Richtung an.
  - *Bank Master:* Bande mit wenig Energieverlust.
- **Loadout:** 3 aus N vor dem Match wählen. Die Fähigkeiten sind ScriptableObjects (`Assets > Create > Kicker Dash > Abilities`), dafür ist die Struktur schon da.
- **KI mit Fähigkeiten:** Je nach Schwierigkeit nutzt der Gegner sie seltener oder schlechter.
- **Lesbarkeit für den Gegner:** Ein scharf geschalteter Zustand sollte sichtbar sein (z. B. glühende Figuren). So entsteht Gegenspiel.
- **Touch-Buttons:** Drei Buttons im `Basic_UI`, die `AbilityController.ToggleArm(slot)` aufrufen.
- **HUD:** Das IMGUI-Platzhalter-HUD durch uGUI/TextMeshPro im `Basic_UI` ersetzen.
- **Multiplayer:** Host-autoritativ. Der Client sendet „Ability scharf (Slot)“, der Host wendet sie an und schickt die Effekte (Farbe, Trail) zurück.

---

## 5. Technik & PC-Plattform

- **Menüs mit Controller:** EventSystem auf `InputSystemUIInputModule` umstellen, in jedem Menü einen Button vorauswählen und Fokus-Highlights setzen.
- **Einstellungsmenü:**
  - Maus-/Stick-Sensitivität und Invertierung
  - Auflösung, Vollbild/Fenster, VSync, FPS-Limit
  - Tastenbelegung: Rebinding über ein `.inputactions`-Asset; die Actions sind dafür schon zentral in `KickerInputActions`
- **On-Screen-Buttons** (Pause, Reset, Audio) auf dem PC ausblenden, es gibt jetzt Tastenkürzel.
- **Seitenverhältnisse:** Für 21:9 und 16:10 das Kamera-FOV bzw. den Abstand dynamisch anpassen.
- **Architektur:**
  - Namespaces und Assembly Definitions einführen.
  - KI zu einer parametrisierten Klasse zusammenführen.
  - `ScoreManager` und `MatchState` (Anstoß, Tor, Pause, Spielende) statt verteilter `Time.timeScale`-Abfragen.
- **Release:** Steamworks.NET mit Steam Input, Achievements und Cloud-Saves. Den Build mit Unity Cloud Build oder GitHub Actions (GameCI) automatisieren.

---

## 6. Empfohlene Reihenfolge

1. **Diesen PR im Editor testen und feintunen:** Sensitivitäten in `ControlSettings`, Limits am `KickerRodMotor`, Werte der Fähigkeiten.
2. **Schussmodell (3.1) ausprobieren** und danach die Stangen auf `MoveRotation` umstellen. Das ist die Grundlage für alles, was sich „echt“ anfühlen soll.
3. **UI:** HUD in uGUI, Einstellungsmenü, Controller-Navigation, Button-Prompts.
4. **Abilities ausbauen:** Loadout, KI, weitere Fähigkeiten, Balancing.
5. **Aufräumen:** `ScoreManager`, KI-Zusammenführung, toten Code entfernen. Danach Multiplayer-Sync für Abilities.
6. **PC-Release:** Steam-Integration, Build-Pipeline, Grafikoptionen.
