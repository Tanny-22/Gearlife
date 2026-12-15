# Second Windows PC verification (v1.3)

No Windows Build was created for this change. The old executable cannot gain the new setup UI from a relay update alone. A new Windows build needs the user's separate approval; the user runs standalone/cross-PC tests.

## First-run HTTPS test

1. Confirm the updated game contains **PC CONNECTION SETUP** and the **Secure Relay / Direct LAN** selector.
2. On the owner PC, create a setup code. On the second PC, authorize with that code within five minutes. Never copy the owner's DPAPI file or install a certificate.
3. Open COPY DIAGNOSTICS on the new PC. Confirm a PC credential exists; record its opaque PC ID. Close/reopen the game and verify the credential is still readable under the same Windows account.
4. Select Secure Relay, enable the controller and START PAIRING. The relay connection should become ready and show a QR plus an optional six-digit phone code. Relay traffic is outbound HTTPS/WSS (normally 443); local port 18765 is not used for this transport.
5. Scan with iPhone Safari. Approve on the second PC. Confirm the mode selector appears without entering six digits. Try Classic Touch, engine/brake/D/GAS, and release every held control.
6. Select a motion mode by tapping it on the phone. Allow Safari sensors if prompted, hold landscape still to calibrate, then test steering. Hybrid must leave pedals/auxiliary controls on the PC keyboard. This is a browser permission step, not a certificate installation.
7. Generate a fresh pairing session, open the same HTTPS website manually and enter its six-digit code. Approve on the PC and repeat the basic drive test.
8. While holding GAS, interrupt the phone connection. Confirm gas/horn/mirror release and keyboard becomes usable. Reconnect or regenerate QR as instructed.
9. Owner PC: list authorized PC IDs, revoke only the test PC ID. Verify its existing session stops and a new Relay session is denied. A fresh owner-issued setup code should authorize it again.

## Direct LAN test (optional, touch only over HTTP)

1. Select Direct LAN and an active private IPv4 belonging to the second PC. Start pairing; the URL must contain THAT address and the configured port.
2. Confirm the PC can open that controller URL. If not, inspect listener/port/Windows URL permissions before assuming a phone or firewall problem.
3. On the phone, use that URL/QR while on a network that permits device-to-device communication. Same SSID does not guarantee reachability (guest networks/client isolation).
4. Keep PC approval and session validation enabled. Select Classic Touch. The HTTP warning for motion is intentional; select Secure Relay for sensor modes.
5. Do not disable Windows Firewall. Any new rule requires separate approval specifying executable, TCP port, network profile and exposure. No rule was added by this update.

## Diagnostic package

Copy the setup page's **COPY DIAGNOSTICS** text and note: Editor or standalone, old/new build, first-run/returning Windows user, selected connection method, and which numbered step failed. The copy excludes secret tokens and pairing codes. Do not share the QR URL/QR image, a setup code, credential files, .dev.vars, OAuth configuration or raw network traces.

For LAN-only investigation, these read-only PowerShell commands can be run manually (replace the port if configured differently):

```powershell
Get-NetTCPConnection -State Listen -LocalPort 18765 -ErrorAction SilentlyContinue |
    Select-Object LocalAddress,LocalPort,OwningProcess
Get-NetConnectionProfile | Select-Object InterfaceAlias,NetworkCategory
```

These commands do not change firewall/network settings. Local success cannot prove the phone can reach the PC. VPNs, proxies, captive portals and local policy still need device-side validation.

## Verified during development on 2026-11-21

- Unity compilation and serialized setup references; actual Play Mode LAN listener and self-access.
- Missing credential rejects startup before QR generation, with actionable setup guidance.
- Simulated fresh credential store on the development PC: owner grant, HTTPS claim, Windows DPAPI activation, per-PC Relay connection, QR and six-digit browser pairing, PC approval and driving, followed by revocation and owner restoration.
- Browser regression over trusted production HTTPS: Classic/Motion/Hybrid transitions, simulated user-gesture sensor permission, calibration, steering+GAS, Hybrid steering-only frames, stale sensor failsafe. This is sensor simulation in desktop Chrome, not physical iPhone validation.
- Relay authorization tests locally and on Cloudflare: no unauthorized issuance, one-use claim, no owner privilege for device tokens, room ownership, six-digit registration, safe ID list, active revocation and denial after revocation.
- Five-minute expiry/rate reset/cleanup tested with the actual registry class and a controlled clock. Wrangler's local proxy may leave TCP close handshakes pending while sockets are already CLOSING; revocation rejects further authorization and drops room messages.

Not performed: new Windows standalone build, execution on a second Windows PC, physical iPhone sensor/permission tests, phone-to-PC LAN reachability, other household networks, or firewall changes. No cross-PC pass is claimed.
