# Project Overview
- Game Title: Bestehendes Projekt „First Game“; kein neuer Spieltitel.
- High-Level Concept: Die Hierarchie-Aufräumarbeiten sind abgeschlossen. Aktuelle Erweiterung: persistente Checkpoints im Waldparcours mit sicherem Respawn und animierter, farbiger Bildschirmmeldung. Die bisherigen Hierarchie-Schritte bleiben als abgeschlossene Dokumentation erhalten; umgesetzt wird ausschließlich der unten ergänzte Checkpoint-Auftrag.
- Players: Bestehender Player und KI-Gegner; unverändert.
- Inspiration / Reference Games: Für diese organisatorische Änderung nicht relevant.
- Tone / Art Direction: Vorhandene Waldumgebung mit Häusern und blauem Portal; unverändert.
- Target Platform: StandaloneWindows64.
- Screen Orientation / Resolution: Bestehende Einstellungen unverändert.
- Render Pipeline: PC_RPAsset, bestehende Pipeline unverändert.

# Game Mechanics
## Core Gameplay Loop
Bestehende Bewegung, Sprungparcours und Gegnerinteraktionen bleiben unverändert. Keine neuen Spielmechaniken.
## Controls and Input Methods
Beide Input-Backends sind laut Projektkontext vorhanden. Keine Änderungen an Steuerung oder Input.

# UI
Keine Änderungen am Spiel-UI. Canvas, Crosshair und HealthBar behalten ihre interne Struktur.
Geplante Hierarchie (leere GameObjects sind aufklappbare Organisationsgruppen):
```
01_Systeme
  GameManager
02_Spieler
  Player (mit vorhandener Kamera)
03_UI
  Canvas
04_Gegner
  Enemy ... Enemy (23)
05_Umgebung
  Terrain
  Haeuser
    alle LogHouse-Instanzen samt ihren Lichtern
  Beleuchtung
    Directional Light
    alle LightPole-Instanzen samt Kindern
06_Parcours
  Plattformen
    Einzelgruppen für bisherige Root-Plattformen
  Baumstaemme
    Einzelgruppen für bisherige Root-TreeTrunks
  Module
    vorhandene Module_Medium_Sprint samt Kindern
07_Portal
  Cube (vorhandener Portal-Aufbau samt Portal, Arch und Torus)
08_Gefahren
  KillPlane
  KillPlane (1)
09_Sonstige
  Cylinder
  Cylinder (1)
```
Die Cylinder bleiben mangels eindeutiger Funktion neutral einsortiert. Namen bestehender Objekte werden nicht geändert. Keine bestehenden Kindhierarchien auflösen.

# Key Asset & Context
- Ändern: Assets/Forest.unity, ausschließlich Organisationsobjekte, Elternzuordnung und Reihenfolge.
- Bestehende Prefabs, Texturen, Materialien, Terrain-Daten und Skripte unverändert lassen.
- Assets/Scripts/JumpGizmoGuide.cs: CacheIgnoredColliders nutzt transform.parent und dessen GetComponentsInChildren<Collider>(). Direktes Sammeln sämtlicher Plattformen unter einem einzigen Elternobjekt würde die Sprungvisualisierung verändern.
- Assets/Scripts/IceJumpGizmo.cs verwendet ebenfalls das Elternobjekt zur Collider-Suche. Vor Umsetzung die relevante Methode vollständig prüfen.
- GameManager, EnemyAI, Health und HealthBar verwenden laut Suche tagbasierte Player-Suche; Player-Tag und Referenzen bewahren.
- Portal ist ein Kind des Root-Objekts Cube. Gesamten Aufbau gruppieren, nicht nur den SpriteRenderer herausziehen.
- Vor Umsetzung Abhängigkeiten der Szene mit verfügbarem Dependency-Werkzeug prüfen; falls nicht verfügbar, AssetDatabase.GetDependencies für direkte Abhängigkeiten und Referenzsuche verwenden. Parent-sensitive Skripte auch außerhalb Assets/Scripts prüfen.

# Implementation Steps
1. Sicherheitsaufnahme der aktuellen Forest-Szene erstellen: vollständige Objektliste, Welttransformationen, aktive Zustände, Tags/Layers, Prefab-Verbindungen und Komponentenreferenzen dokumentieren. Ungespeicherte Änderungen berücksichtigen; Undo für alle Änderungen registrieren. Dependency: Genehmigung.
2. Parent-sensitive Skripte und Terrain-NavMeshSurface-Einstellungen prüfen. Gruppierung darf die Menge der eingesammelten NavMesh-Geometrie nicht ändern; nicht neu backen. Bei weiteren problematischen Hierarchieannahmen betroffene Objekte zunächst unverändert lassen und berichten. Dependency: Schritt 1.
3. Leere Organisationsgruppen mit Position null, Rotation Identität und Scale eins anlegen. Root-Gruppen gemäß Mockup in fester Reihenfolge sortieren. Kein Collider, Renderer oder Gameplay-Skript auf Gruppen. Dependency: Schritt 2.
4. Bestehende Root-Objekte zuordnen; SetParent mit worldPositionStays=true verwenden. Bestehende Prefab-Instanzen nicht entpacken. Interne Hierarchien inklusive Kamera, Hausbeleuchtung, Modulaufbau und Portal-Aufbau bewahren. Dependency: Schritt 3.
5. Für jede bislang elternlose Plattform oder jeden TreeTrunk mit JumpGizmoGuide eine eigene neutrale Einzelgruppe erstellen und nur die gesamte bisherige Objektstruktur darin platzieren. Dadurch entspricht die Collider-Menge der Elternsuche weiterhin der ursprünglichen Objektstruktur. Bereits verschachtelte Elemente und Module intern unangetastet lassen. Dependency: Schritte 2–4.
6. Innerhalb der Gruppen natürliche, nachvollziehbare Reihenfolge verwenden (Enemy, Enemy (1), Enemy (2) usw.). Bestehende Objektnamen und aktive Zustände nicht ändern. Dependency: Schritte 4–5.
7. Prüfungen durchführen, Szene erst bei erfolgreicher Prüfung speichern. Dem Nutzer kurz erklären, dass die Gruppen wie Ordner aufklappbar sind und neue Objekte in die entsprechende Gruppe gezogen werden können; Gruppen selbst nicht verschieben oder skalieren. Dependency: Schritt 6.

# Verification & Testing
- Vorher/nachher: identische Anzahl bestehender Objekte, Komponenten und Referenzen; nur geplante leere Gruppen kommen hinzu.
- Weltposition, Weltrotation und Weltgröße sämtlicher bestehender Objekte innerhalb kleiner Float-Toleranz unverändert.
- Alle 24 vorhandenen Enemy-Root-Instanzen einsortiert; Haus- und Laternenanzahl unverändert.
- Player/Kamera, Canvas/HealthBar, Portal-Aufbau und alle Prefab-Verbindungen erhalten.
- Pro JumpGizmoGuide/IceJumpGizmo die Menge der ignorierten Collider vor und nach Gruppierung vergleichen. Bestehende verschachtelte Strukturen unverändert.
- NavMeshSurface-Sammelbereich und Terrain-Zuordnung prüfen; keine unbeabsichtigte Änderung der Navigation.
- Manuell: Szene optisch identisch, Sprung-Gizmos plausibel, Player-Bewegung, Gegnerverfolgung und HealthBar funktionieren im kurzen Play-Mode-Test. Console auf neue Fehler prüfen.
- Szene speichern und Hierarchie erneut prüfen. Bei Abweichungen betroffene Gruppierung rückgängig machen statt Gameplay-Skripte beiläufig zu ändern.

# Aktueller Auftrag: Persistente Checkpoints
## Game Mechanics
### Core Gameplay Loop
- Durch die bisher „Spawnpoint 2“ und „Spawnpoint 3“ genannten Plane-Bereiche laufen, dabei Checkpoint 2 bzw. 3 aktivieren und nach Tod dort wieder starten.
- Checkpoint 3 ersetzt Checkpoint 2 dauerhaft. Erneutes Betreten von Checkpoint 2 darf den Fortschritt nicht zurücksetzen. Jede Stufe meldet sich nur beim tatsächlichen Fortschritt.
- Nutzerentscheidung: Fortschritt bleibt auch nach Schließen und Neustarten des Spiels erhalten. Lokale Speicherung per PlayerPrefs, mit stabilem szenenspezifischem Schlüssel und Versionskennung; nur Checkpoint-ID speichern, keine veralteten Weltkoordinaten.
- Neue Sitzung lädt die ID und löst sie gegen die explizit registrierten Checkpoints auf. Unbekannte/veraltete IDs führen sicher zum ursprünglichen Start. Beim Laden keine neue „Checkpoint reached“-Meldung.
- Bestehendes RespawnAll-Verhalten für Gegner, Projektile, Gesundheit und Bewegungsreset bleibt bestehen.
### Controls and Input Methods
Keine Änderung der Bewegungssteuerung. Aktivierung durch 3D-Trigger und Player-Identität, nicht Tastendruck. Beide Input-Backends sind vorhanden. Neue UI-Schaltfläche per uGUI-Button und bestehendem EventSystem; ein fehlendes EventSystem erst nach Backend-Prüfung kompatibel einrichten.

## UI
Bestehender Screen-Space-Overlay-Canvas, Referenzauflösung 1920x1080.
```
          [ cyan-magenta Akzentlinie ]
          CHECKPOINT REACHED
          Checkpoint 2 / Checkpoint 3

     (Fadenkreuz bleibt frei in der Mitte)

[Fortschritt zurücksetzen]   (kleiner Button unten rechts)
```
- Meldung oben mittig, kräftiger cyan/magenta/goldener Text, dunkler Schatten/Outline und dezente dunkle Hintergrundfläche. Lesbar vor Wald und Portal, kein Vollbildblitz.
- Kurzes Scale-Pop und Slide-in (~0,2 s), sichtbar ~2 s, Fade-out ~0,4 s, unscaled time. Standardmäßig unsichtbar; dekorative Elemente blockieren keine Raycasts.
- Aktiven UI-Texttyp und verfügbare Fonts vor Umsetzung prüfen und verwenden; bei TMP die Font-Ressourcen und Referenzen prüfen, keine neue Schrift herunterladen.
- Kleine klar beschriftete Reset-Schaltfläche löscht ausschließlich den Checkpoint-Speicher, setzt den Lauf zurück zum Anfang und blendet die Meldung aus. Bei gelocktem Cursor im laufenden Spiel nicht störend; bei Pause mit freiem Cursor bedienbar. Keine neue Taste und kein pauschales PlayerPrefs.DeleteAll.

## Key Asset & Context
- Ändern: Assets/Scripts/GameManager.cs und Assets/Forest.unity.
- Neu: Assets/Scripts/Checkpoint.cs, Assets/Scripts/CheckpointNotification.cs; optional eigene kleine Persistenz-Hilfsklasse für isolierte Tests, sofern sinnvoll.
- Bestehend: GameManager.SetCheckpoint(Transform) setzt bereits Respawn-Pose; RespawnAll() setzt Health und Bewegung zurück. Neue ID-basierte Fortschrittsmethode ergänzen, bestehende Signatur kompatibel halten und Aufrufer prüfen.
- Health.Die() und KillPlane.OnTriggerEnter() rufen bereits RespawnAll(); keine unnötigen Änderungen an diesen Skripten.
- Assets/Prefabs/GameManager.prefab ist ein abhängiges Asset. Szenenreferenzen als Overrides setzen, Prefab nicht unnötig verändern. Vor Implementierung Abhängigkeiten erneut prüfen (AssetDatabase.GetDependencies und Referenzsuche als Ersatz, falls kein Dependency-Werkzeug verfügbar).
- Beide Spawnpoint-Planes sind derzeit unsichtbare, vertikale Unity-Planes mit nichtkonvexem MeshCollider (kein Trigger); sie benötigen BoxCollider-Trigger mit endlicher Dicke. Bestehenden blockierenden MeshCollider deaktivieren, nicht den sichtbaren Parcours verändern.
- Checkpoint 2 Position: (116.24,45.82,83.09), Boden darunter Terrain bei y=43.67 bzw. TreeTrunk bei y=43.10. Checkpoint 3 Position: (116.94,40.84,175.25), Plattformoberfläche bei y=40.35. Plane-Rotation ist 90° um X und darf NICHT als Spieler-Respawnrotation verwendet werden.
- Eigene Respawn-Marker mit aufrechter Rotation, Richtung vorwärts auf dem Parcours und Capsule-Abstand über tragfähigem Boden platzieren. Raycasts, Capsule-Overlap und Plattformrand prüfen; Trigger-Pose ist kein ungeprüfter Respawnpunkt.
- Hierarchie hat sich inzwischen geändert (01_Systems, 02_Player etc.); vorhandene Gruppen erkennen statt alte Namen voraussetzen. Neue Checkpoints gemeinsam unter einer passenden Checkpoints-Gruppe sammeln, bestehende Objektreferenzen bewahren.

## Implementation Steps
1. Aktuellen Player, Collider, GameManager, UI-Textsystem, EventSystem, alle SetCheckpoint-Aufrufer und abhängige Assets untersuchen. Ursprünglichen Startpunkt vor geladenem Checkpoint gesondert bewahren. Dependency: Genehmigung dieses ergänzten Auftrags.
2. Checkpoint-Komponente implementieren: stabile ID 2/3, expliziter Respawn-Marker und Manager-Referenz. OnTriggerEnter prüft über attachedRigidbody/Parent, ob es wirklich der registrierte Player ist. Nur gültiger, höherer Fortschritt wird akzeptiert; Gegner und Mehrfachcollider ignorieren. Dependency: 1.
3. GameManager um registrierte Checkpoints, CurrentCheckpointId, idempotente Aktivierung, Save/Load und ResetCheckpointProgress erweitern. Initialisierung so ordnen, dass Player und Marker vor Load/Teleport bereit sind; keine Start-Reihenfolge-Abhängigkeit zwischen Komponenten. RespawnAll bleibt zentral. Save beim tatsächlichen Fortschritt und Reset; IDs validieren. Dependency: 2.
4. Spawnpoint 2/3 in Checkpoint 2/3 umbenennen, jeweils BoxCollider-Trigger und sicheren Respawn-Marker einrichten. Vorhandenen Plane-MeshCollider deaktivieren. Marker-Positionen durch Bodentest und Player-Capsule-Overlap verifizieren; bestehende Levelgeometrie nicht verschieben. Manager-Referenzen explizit verbinden. Dependency: 2–3.
5. CheckpointNotification implementieren und im vorhandenen Canvas gestalten. Nur bei neu akzeptiertem Checkpoint anzeigen; bestehende Animation ersetzen statt mehrere Coroutines zu stapeln. CanvasGroup-Alpha und Animation nach Abschluss zurücksetzen. Reset-Button an dedizierte Fortschrittsreset-Methode binden, mit Rückkehr zum ursprünglichen Start. Dependency: 3–4.
6. Tests und visuelle Prüfung durchführen; Änderungen mit Undo unterstützen, Szenen-Overrides und Assets speichern. Testdaten dürfen echten Spielerfortschritt nicht überschreiben: vorhandenen Save-Wert sichern und nach Tests exakt wiederherstellen oder isolierten Testschlüssel verwenden. Dependency: 5.

## Verification & Testing
- Vor Checkpoint-Aktivierung: Tod und KillPlane respawnen am ursprünglichen Start.
- Durch Checkpoint 2 laufen: ID 2 gespeichert, Meldung einmal sichtbar, nach tödlichem Schaden/Absturz Respawn bei Marker 2 mit voller Gesundheit, null Geschwindigkeit und aufrechter Blickrichtung.
- Checkpoint 3 danach: ID 3 ersetzt ID 2; Tod respawnt bei Marker 3. Zurücklaufen durch 2 und wiederholtes Betreten von 3 lösen weder Rückstufung noch Meldung aus.
- Auch direkt zuerst Checkpoint 3 betreten funktioniert. Gegnerkontakt und fremde Collider aktivieren nichts.
- Spieler physikalisch durch beide Trigger bewegen (nicht nur Methoden direkt aufrufen); keine Blockade oder Trigger-Tunnelung im normalen Sprint.
- Neue Sitzung/Scene-Reload lädt gespeicherte ID 2/3 und startet am aktuellen Marker, ohne Meldung oder Reset der Gegner durch unnötige Start-RespawnAll-Aufrufe.
- Ungültige ID, fehlender Marker und fehlender Save führen sicher zum Anfang mit hilfreicher Warnung, ohne NullReferenceException.
- Reset-Button bei Pause bedienbar: spezifischer Save gelöscht, Fortschritt 0, Startpose und Gesundheit wiederhergestellt. Nach Neustart bleibt Start aktiv.
- Respawn-Capsule an beiden Markern frei; Bodenkontakt, keine 90°-Rotation, kein erneuter Soforttod. Bestehendes Gegner-/Projektilreset bleibt korrekt.
- UI bei 1920x1080 und kleinerer Auflösung prüfen: Text lesbar, nicht abgeschnitten, Fadenkreuz frei, Farbigkeit mit ausreichend Kontrast; Meldung nach ~2,6 Sekunden vollständig unsichtbar und bei Pause sauber animiert.
- Game-View-Aufnahme während aktiver Meldung prüfen, PlayMode-Tests ausführen, Console auf neue Fehler prüfen. Test-Saves und temporäre Testassets anschließend bereinigen bzw. wiederherstellen.

