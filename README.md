# Shaqlaba

**English** · [العربية](docs/README.ar.md)

Fix Arabic and English text typed with the wrong keyboard layout on Windows. Select the text and press **F8** to correct it in place.

كتبت والكيبورد على اللغة الغلط؟ اضغط **F8** لتصحيح النص بمكانه. [اقرأ الدليل بالعربية](docs/README.ar.md).

[Download Shaqlaba.exe for Windows x64](https://github.com/updowner/Shaqlaba/releases/latest/download/Shaqlaba.exe) · [Release notes and SHA-256 checksum](https://github.com/updowner/Shaqlaba/releases/latest)

Shaqlaba maps keys between **US English** and **Arabic (101)**. It checks each part of a sentence separately, so you can fix one word without switching the rest of the sentence to another language.

| What you typed | After F8 |
| --- | --- |
| `hgsghl ugd;l` | السلام عليكم |
| `اثممخ صخقمي` | hello world |
| انا اليوم بدي hulg مشروع جديد باستخدام Python | انا اليوم بدي اعمل مشروع جديد باستخدام Python |
| `hkh phff hulg شه شلثىف hgd,l` | انا حابب اعمل ai agent اليوم |
| `VS Code lvpfh ,whv uk];` | VS Code مرحبا وصار عندك |

## Quick start

1. Run **Shaqlaba.exe**. No installation is required. Look for the two arrows in the Windows system tray, including the hidden icons menu.
2. Select a passage or place the cursor in a text field. **Without a selection, F8 checks the entire field**, which can include a whole document.
3. Hold **F8** for about 0.4 seconds to preview a correction. Release the key to apply it or press **Esc** while holding it to cancel.
4. To restore the original text, repeat the same shortcut within two minutes. Leave the cursor at the end of the corrected passage or select that passage again.

The executable is unsigned. You can verify its SHA-256 checksum against the release notes or [build from source](#build-and-test).

## Default shortcuts

| Shortcut | Action |
| --- | --- |
| **F8** | Correct likely layout mistakes in the selection or the entire field. |
| **Hold F8** | Preview the proposed correction or restoration. |
| **Ctrl + F8** | Check the last word before the cursor. |
| **Shift + F8** | Check the last sentence before the cursor. |
| **Alt + F8** | Swap every mapped key, including protected words. |
| **Repeat the shortcut** | Switch between the original and corrected versions while the field is unchanged. |
| **Ctrl + Z** | Use the editor's own undo command, where supported. |

If F8 is already reserved, Shaqlaba tries another shortcut. Hover over the tray icon to see the active shortcut. Choosing F9 also moves the word, sentence and literal-swap shortcuts to F9.

## Settings

Right-click the tray icon to open the menu. The app interface is in Arabic.

- **Personal dictionary** protects names and technical terms from smart correction. Enter one word per line and save. To remove a word, delete its line and save again.
- **Language indicator** briefly shows a green Arabic letter or a blue EN near the caret when the layout changes. It appears near the mouse pointer when the caret location is unavailable.
- **Switch layout after correction** asks the editor to use the language of the last corrected word.
- **Selection only** prevents F8 from checking an entire field by accident. The last-word and last-sentence shortcuts still work at the cursor.
- **Typing suggestions** are off by default. When enabled, Shaqlaba checks up to 120 characters before the cursor after a short pause. If it finds at least two likely corrections, it shows a suggestion. Press F8 to check the field. Selection-only mode disables suggestions.

## How correction works

Shaqlaba checks words against a built-in vocabulary that includes Levantine Arabic, available Windows spelling dictionaries and your personal dictionary. It checks the whole word before treating symbols as punctuation. For example, the comma in `,whv` maps to و, and the semicolon in `uk];` maps to ك.

When two nearby words clearly map to Arabic, Shaqlaba can also convert an unfamiliar word that looks like it was typed on the same layout. This preserves the original keystrokes, including spelling mistakes. Smart mode leaves text before the first change in place. To convert a passage that smart mode skipped, select it and press **Alt + F8**.

Smart correction tries to preserve URLs, email addresses, file paths and code. These checks use text patterns and can miss unusual formats. Corrections use plain text and may remove formatting. Some editors restrict text access, selection or layout switching. Each correction is limited to 50,000 UTF-16 code units.

## Privacy and storage

- Correction runs locally. Shaqlaba does not log keystrokes or send text to a remote service. It skips password fields that applications identify to Windows.
- To restore the exact original keystrokes, Shaqlaba keeps the last edited passage and a fingerprint of the field in memory for up to two minutes. This preserves distinctions such as `gh` and `b`, which both produce لا.
- Standard Windows edit controls support direct replacement. In browsers and some other apps, Shaqlaba temporarily uses the clipboard and restores its contents if another application has not replaced them. Allow a moment before copying or pasting again.
- Settings and personal words are saved in `%LOCALAPPDATA%\Shaqlaba\settings.txt` and `words.txt`. Existing users may still use the previous `%LOCALAPPDATA%\Keyboard Mess` folder. Shaqlaba does not add itself to Windows startup.

## Build and test

Use PowerShell on Windows x64 with the .NET Framework 4.x compiler installed. Run these commands from the repository root. Exit any running copy of Shaqlaba before rebuilding the executable.

```powershell
.\Build.ps1 -Core
.\Build.ps1
```

The first command checks keyboard mappings, smart correction and restoration without opening test editors. The second builds `Shaqlaba.exe`.

For interactive tests, keep the test windows in the foreground. Run the live shortcut checks only when Shaqlaba is running with its default shortcuts.

```powershell
.\Build.ps1 -Test
.\build\Tests.exe --live
```

The application icon is included in `src`. Run `.\MakeIcon.ps1` to regenerate it.
