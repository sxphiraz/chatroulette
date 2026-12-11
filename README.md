# Chatroulette

Een korte horrorgame in Unity. Je speelt een meisje dat 's avonds op Chatroulette gaat en bij een jongen uitkomt die steeds enger wordt. Er zijn 7 eindes en een bonus.

Gemaakt voor het keuzedeel Basis programmeren van games Software Developer, leerjaar 2.

## Downloaden

[Chatroulette_Windows.zip](https://github.com/sxphiraz/chatroulette/raw/gh-pages/Chatroulette_Windows.zip) uitpakken en `Chatroulette.exe` openen.

## Starten in Unity

1. Open de map in Unity Hub met Unity **6000.6.0f1**.
2. Open de scene `Assets/Scenes/SampleScene.unity`.
3. Druk op Play.

## Besturing

| Wat | Hoe |
|---|---|
| Vreemden skippen aan het begin | elke toets |
| Haar berichten typen | elke toets typt verder, **Enter** verstuurt |
| Naam invullen | typen en **Enter** |
| Keuzes, screenshot, Next, telefoon | muis |
| Dingen in je kamer bekijken | klik op je eigen webcam |
| Bestanden bekijken na een einde | klik op de icoontjes op het bureaublad |
| Game afsluiten | **Esc** |

## Mappen

- `Assets/scrips` alle scripts 
- `Assets/DialogNods` alle stukjes van het gesprek
- `Assets/sprites` afbeeldingen
- `Assets/sound` geluiden
- `Documentatie` GDD en testrapport

## Belangrijkste scripts

| Script | Wat het doet |
|---|---|
| `ChatUIController` | speelt het gesprek af, keuzes, typen |
| `DialogNode` | één stukje gesprek (ScriptableObject) |
| `GameState` | flags, naam, meter en bewijs van één run |
| `EndingTracker` | onthoudt gevonden eindes (PlayerPrefs) |
| `EndingManager` | eindes chat sluiten en stalker |
| `ReportCutscene` | rapporteren (banned / not enough proof) |
| `TellSomeoneCutscene` | iemand appen met de telefoon |
| `SkipHimEarly` | Next-knop en het skip-einde |
| `StrangerBonus` | de bonus met de vreemden |

## Testen

Alle eindes wissen: rechtermuisknop op het component `EndingsFoundText` onder StartScreen en kies **Reset all endings**.

Het testrapport staat in `Documentatie/Testrapport_Chatroulette.docx`.

## Versiebeheer

Git, met de repository op GitHub: https://github.com/sxphiraz/chatroulette

## Evaluatie

Wat ging goed: ik was snel begonnen en had snel een idee.

Wat ging minder goed: de documentatie, ik was telaat begonnen met documenteren en moest dit later allemaal nog maken.

Wat ik de volgende keer anders zou doen: eerder beginnen met de documentatie.
