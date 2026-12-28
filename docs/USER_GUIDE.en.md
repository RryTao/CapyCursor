# CapyCursor Full User Guide

> Back to Home: [README.en.md](../README.en.md) · [简体中文手册](USER_GUIDE.md)

This guide covers detailed shortcuts, screenshots, clipboard workflows, dictation, Inbox, scheduled reports, pet customization, and privacy settings.

---

## First five minutes

1. On **Windows 10 or 11, 64-bit**, extract the entire portable package. Keep the `engine` folder beside `CapyCursor.exe`. Run the executable. The portable package includes Node.js.
2. Press **Alt+E** for Studio. Click the globe beside the app name at the top left. If you see Chinese, choose **English**. You can also right-click the tray icon and choose **语言 / Language**. The app remembers your choice. A new installation starts in Simplified Chinese on a Chinese Windows interface and in English otherwise.
3. Press **Alt+Q** and type `To-do: Review the proposal` or `Remind me in 15 minutes to take a break`. Open **Agenda** to check the result. These commands work offline. Ordinary chat uses scripted demo replies until you connect a model.
4. For AI chat, open **Preferences → Models**. Choose a provider, enter your key in the API key field and select **Test & use**. The test sends a short request and may use credits. For a local server, start it first and check the endpoint and model under Advanced. Keep keys out of chat. A successful test and save switches the chat model for all assistants.
5. Select a paragraph in another app and press **Alt+W**. Edit the excerpt if needed. Check the assistant and text before you send. When the question box is empty, clicking an AI action sends the selection and instruction immediately.

The interface, built-in names and templates switch locally. Your notes, drafts, custom names, saved instructions, chats and existing schedules keep their original text. Choosing English also sets English as the default for new replies, including in an open chat. You can ask for a different language or a translation. Results depend on your model.

## Everyday shortcuts

| Shortcut | Action |
| --- | --- |
| Alt+Q | Open Quick Ask |
| Alt+W | Bring selected text into an editable preview |
| Alt+E | Show or hide Studio |
| Alt+S | Snip a region and choose what to do with it |
| Alt+R | Dictate in chat or use the dictation bar in another app |
| Alt+V | Open clipboard history |
| Alt+T | Send the selection directly for translation. Use Alt+W first for sensitive text |
| Alt+H | Hide or restore the assistant and its windows |
| Alt + middle click | Send the main companion to the edge or call it back |
| Alt + left drag | Pick up a companion and move it |

**While you drag** — Hold the left mouse button and drag a file, move a window, or select text. Your main companion stays put and follows the pointer with wide eyes. Release to resume following or to stay where you left it. A docked companion peeks out from the edge. Drag close to your companion and pause for about a second without releasing the button to trigger a melon hug. Move again to put the melon away. File drops take priority. Turn off **Melon hug when you drag close and pause** in Preferences to keep just the gaze. You can still preview the hug manually.

In **Preferences → Hotkeys**, click a shortcut to change it. Backspace disables it and Esc cancels the edit. If another app already uses a shortcut, choose a free combination. Middle click means pressing the wheel. Scrolling still works normally.

In Studio, Alt+1 through Alt+5 open Chat, Team, Pet market, Pet studio and Preferences in that order. In Quick Ask, Alt+1 through Alt+4 run the four visible actions. Use the mouse for all follow-up steps. Enter sends, Shift+Enter adds a line and Esc dismisses the current view.

Open **Quick Ask** with Alt+Q and drag any edge or corner to resize it. Drag the diagonal lines in the bottom-right corner to change both dimensions. Release to save the size across sessions. Press Esc while dragging to cancel, or double-click the bottom-right corner to restore the default. On a smaller display, the window temporarily fits the screen without overwriting the saved size.

## Screenshots, text and files

- **Alt+S** lets you copy, save, retake or pin a screenshot. Drag a pin to move it, scroll to zoom and double-click to close. You can keep up to five pins until exit. Pins hide with the app and during full-screen use when that option is enabled.
- **Local OCR** extracts text using installed Windows recognition components. Review the text before copying it or using it as a selection. If recognition fails, the app does not upload the image. AI image actions send it to the selected model and require image support.
- **Alt+W** offers summaries, explanations, translation and rewriting. Right-click one of the four buttons to customize its name and instruction. For example, name a button `Deadlines` and ask it to list only dates and deliverables stated in the text.
- **Alt+V** opens clipboard history. Choose a text item, click **Select**, then pick more items in order. **Merge** pastes them together. **One by one** opens a small bar that pastes one item per click. Neither presses Enter.
- Drop text, an image or files on a pet, including one at the edge. Check the preview and recipient. A message accepts up to eight attachments, each file up to 20 MB. Dropping a folder lists up to 40 top-level names. The list excludes file contents and subfolder contents. Use **File list** to inspect the selection locally.
- Failed sends keep drafts in their original chats. Save important drafts elsewhere before quitting. Stopping a reply cannot undo actions that have already run.

## Inbox, reminders and reports

Use the **Notes** menu on selected text, a reply or a clipboard item. Save it locally, mark it for a report or choose **Later**. Open **Studio → Agenda → Inbox** to review dates, edit notes and change what is included. Images stay on this PC. Review the extracted text and include that text if you want to use it in a report.

| Type this without an attachment | What happens |
| --- | --- |
| `To-do: Check the brief` | Saves a to-do. The app may also sync it to the assistant's memory |
| `Remind me tomorrow at 9 am to call Alex` | Creates a one-time reminder while the app is running |
| `Show reminders` or `My to-dos` | Shows upcoming reminders or to-dos |
| `Every Friday at 4 pm summarize progress` | Opens the schedule for review before saving |
| `Scheduled tasks` | Opens the task list |

Quick timers and ordinary spoken or typed reminders expire on exit. **Later** reminders survive restarts. You can choose ten minutes from now, 5:30 pm or tomorrow at 9 am. If 5:30 pm has passed, that choice moves to tomorrow.

### Schedule a daily report

1. Open the chat where you want the report. For a separate context, start a new chat. Press Alt+E, open **Agenda → Tasks** and choose **Daily report**. You can also start from Inbox.
2. Confirm the assistant, destination, local time and repeat days. Weekdays means Monday through Friday, including holidays. Edit the instructions and choose the sources.
3. **Chat only** uses the chat context. **Selected notes** adds that assistant's checked text for the report date. **Notes + to-dos** also adds that assistant's tasks completed that day and still-open tasks created that day. If a notes-based report has no eligible sources, the run is skipped without sending a model request. Removing a source later does not remove it from an earlier chat.
4. Save and enable the task. In demo mode new tasks are saved paused. Connect a model, then enable them. Enabled tasks and **Run now** can use model credits and follow your existing tool permissions. Check the scope before enabling them.
5. Keep the computer awake, CapyCursor running and the model available. A short notification appears near the pet, including when docked. Open it to read the result in the original chat. Notifications wait while the app is hidden or a full-screen app is active. Review missed tasks before running them after a restart.

The other templates are **Morning priorities**, **Friday brief** and **Project watch**. Project watch can skip the notification when the model explicitly reports no updates. Pausing or deleting a schedule stops future runs. Work already started can continue.

## Speech and appearance

- Windows offline dictation uses the speech pack for the selected language. A microphone and Windows permission are required. Optional cloud speech sends recordings to the configured service. An explicitly chosen voice takes priority over automatic voice selection.
- Dictate into a supported text field with Alt+R. Standard editable fields with a visible caret may receive the text directly. For a browser or custom editor, review the text, return to the intended field and use **Paste back**. Pasting replaces clipboard contents. CapyCursor never presses Enter for you. Standard password and read-only fields are excluded. Check the destination in apps with custom controls.
- Try “Follow me”, “Stay here”, “Go to the edge” or “Open Studio” in assistant voice mode. “Switch to assistant Honey” calls a named assistant. Dictation into another app treats the words as text.
- Right-click the tray icon and choose **Pet & bubble size**, or go to **Preferences → Agenda & pet**. Each slider goes from −50% to +50% in one-point steps. Drag to preview, release to save and use **Reset** for either slider. The pet’s 0% setting is 20% larger than the earlier default. The bubble’s 0% setting keeps the original text size. Task and voice notifications follow the bubble setting, with minimum sizes for text and controls.
- Press **Alt + middle click** to send the pet to the edge at a gentle run. Press it again to call the pet back. It starts moving immediately from the edge at its usual following speed. If you move the mouse, it turns toward the pointer and slows down as it gets close. You can also select **Recall** in Studio or **Call pet back** from the tray menu.
- Changing the pet’s size keeps its running pace the same. Move the pointer near the edge to see built-in pets lean out. A flat imported image has no separate head joint.

### Make a pet that watches your cursor

Press **Alt+E** and open **Style → Create & cursor**. To try the expression, choose **Puppy eyes** under **Actions** or hold the left mouse button and drag across the preview.

- **Create in chat.** Try “Make a desktop pet with matcha-green fur, floppy bunny ears and a small strawberry on its head.” The app matches your description to a supported body, pattern and accessory. All 3D pets, including the ones you already made, can turn their heads, track the pointer, raise their paws, squirm when picked up, peek and run to the edge or back to you.
- **Draw a pet.** One image request asks your selected provider for a 3×3 sheet with a resting pose, two running poses, three gaze directions, a lifted pose, a peek and a nap. The app removes the background locally. Results depend on the model. If it recognizes only one pose, it tells you. If it finds no pet, your current look stays in place. There are no automatic retries. Single images can turn and tilt, but their eyes and paws cannot move independently.
- Sending a design brief or requesting an image may use model credits. Previewing, dragging and switching poses run locally. When sharing a pet egg with a pose sheet, use a version that supports pose sheets on both devices.

## Data and privacy

Settings and history live under `%LOCALAPPDATA%\CapyCursor` for the current Windows account. A portable copy uses the same data folder. Quit from the tray before backing up the entire folder. Keep this folder private.

- `settings.txt` holds preferences. Saved keys use Windows account protection. Another account may require you to enter them again.
- `assistant-data` contains conversations, workspaces, assistant memory and tasks. `inbox` stores notes and Later reminders protected for the current Windows account.
- `todos.dat` and text in `clipboard.dat` use encoding without encryption. Clipboard history is on by default. Unpinned history holds up to 40 text entries and five in-memory images. Pause history before copying sensitive material.
- Chat, attachments, translation, selected report sources and cloud speech may leave your device for the services you choose. Use a local model where appropriate. Review permissions before sharing an assistant, authorizing browser actions or delegating work. Screen capture protection cannot block every capture tool.
