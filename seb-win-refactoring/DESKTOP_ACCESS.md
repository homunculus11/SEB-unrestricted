# Normal desktop access for Windows exams

This fork extends the existing **Security > Kiosk mode > None** choice in the
Windows configuration tool. Select **None (allow normal desktop access)** when
creating an exam configuration for students who need to use Windows and other
applications during an exam. Leave the exam's own password and the SEB
quit/unlock password configured as required; this change does not alter either
password check.

With this choice, SEB runs on the normal desktop. Windows handles Alt+Tab,
the Explorer shell stays available, and SEB does not intercept system keys or
mouse actions, terminate other applications, clear the system clipboard,
restrict displays, or apply its Windows service restrictions. The exam browser
itself still follows the browser settings in the configuration.

Screen capture is available in this mode. SEB does not exclude its windows
from screenshots or recording, and the normal Windows Print Screen and
snipping shortcuts remain available. For the local Moodle test exam, its SEB
template also enables `allowScreenSharing` and `enablePrintScreen`.

Moodle's **Open this exam with Safe Exam Browser** button uses a `seb://` URL
for HTTP sites or `sebs://` for HTTPS sites. The current test machine
registers the Desktop Access launcher in the current user's
`Software\Classes\seb` and `Software\Classes\sebs` keys. The same launcher is
available from Windows Search and at
`C:\Users\Niku\Desktop\SEB-Unrestricted-Desktop\Safe Exam Browser (Desktop Access).exe`.
The launcher passes a clicked Moodle link to SEB regardless of the site's
hostname. SEB then retrieves that quiz's configuration. If the site requires
login before it serves the configuration, SEB displays the login page first;
Chrome's login cookies are not shared with SEB.
Before a launch, the wrapper archives any stale crash-report marker under
`%LOCALAPPDATA%\SafeExamBrowser\Logs` so an old crash dialog cannot hold the
new session at startup. The original runtime and client log files remain.

Double-clicking the launcher opens a URL entry window. Paste the Moodle quiz
page URL (for example, `https://school.example/moodle/mod/quiz/view.php?id=42`),
or a `seb://` or `sebs://` link from its launch button. The launcher turns a
quiz page URL into that site's SEB configuration link and opens it. It also
accepts an existing local `.seb` file or an HTTP(S) URL to a `.seb` file.
The **Local test quiz** button in that window still starts the bundled Moodle
services when needed and opens
`SafeExamBrowser-App\computer-science-practice.seb`.

For the local test button, the launcher refreshes the packaged `.seb` file from
that Moodle quiz's SEB settings, including its hashed quit password. The bottom-right
SEB Quit button asks for that password; for this local test quiz it is `admin`.
The quiz itself has no password. The launcher stops with a clear error if
Moodle's configuration does not permit normal desktop access, screenshots, or
password-protected quitting.
For a Moodle button, the runtime rejects exam configurations that require
kiosk mode or lack an enabled taskbar, Quit button, or quit password. The
Moodle administrator must provide a compatible normal-desktop SEB
configuration. The local shortcut aborts with an error message if its
configuration or server is missing.

Global SEB shortcuts, including Ctrl+Q, are inactive in this mode so they do
not interfere with other applications. Keep SEB's taskbar and Quit button
enabled if students should be able to exit by entering the configured quit
password.

Suspension and integrity lock monitoring is disabled in this normal-desktop
mode. On the test machine, suspension monitoring had incorrectly opened a red
lock screen during ordinary desktop use. The in-app Quit password validation
is independent of that monitor and remains enabled.
The shared lock-screen path now also ignores any remaining lock request in
normal-desktop mode, including a request from SEB Server. Kiosk-mode sessions
retain their normal lock-screen behavior.

The Release client and runtime are packaged locally; no installer has been
made. The current local smoke test confirmed that Moodle's login rendered in
SEB with no kiosk mode and that its Quit button and contents were visible in
a screen capture. Before deployment, test a complete quiz attempt, Alt+Tab,
multiple displays, and correct and incorrect quit passwords with the same
configuration and exam system the students will use. An exam system or SEB
Server may reject an unofficial client or a configuration whose integrity
keys no longer match; this fork does not change those checks.
