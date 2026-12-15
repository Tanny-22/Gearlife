# Mobile Controller

Open **Settings → Controls → Mobile Controller**, enable the controller, select the PC's LAN address, and choose **Start Pairing**. Scan the generated QR code to send a pairing request automatically, or open the local URL on the phone and choose **Enter Code**. Approve the pending device on the PC. Select **Mobile**, return to the game, and use the controller in landscape.

## Transport and Windows packaging

The game serves the controller and API on one HTTP origin at the selected private IPv4 address. The default TCP port is 18765. Pairing grants a short-lived QR token and six-digit code for the same pairing window, one pending approval request, and one approved controller. The default window is 120 seconds and can be adjusted on the service prefab. Eight incorrect numeric attempts lock the code until it is regenerated. API requests use bearer authentication and check the exact Host and Origin. The QR token lives in the URL fragment and is cleared from the address bar by the page. The browser exchanges versioned, bounded input snapshots and vehicle telemetry about 29 times per second over same-origin HTTP. The Windows Unity Editor did not complete a WebSocket upgrade in testing, so this version uses the verified HTTP transport. Traffic is unencrypted. Use a private network you trust and avoid forwarding the port publicly.

Windows packages the existing StreamingAssets/MobileController directory with the player. The service runs inside Unity via HttpListener. No sidecar executable, public website, or browser download is needed. If Windows asks about network access, allow the game on the Private profile. If the phone cannot open the pairing page, ensure both devices can reach each other, select the Wi-Fi or Ethernet address appropriate for that network, and check for guest-network isolation or a local firewall rule. Loopback is provided for Editor-only PC tests.

Unity consumes validated frames on the main thread. The manager prefab exposes the port, input timeout, and disconnect braking settings. The defaults are 450 ms without valid inputs, followed by 36 percent brake demand for 1.1 seconds, then normal keyboard control. Returning after an interruption requires a neutral input frame. A brief interruption allows the same browser tab to reconnect. **Disconnect** or **Regenerate QR Code** revokes the existing session.

## Motion steering on iPhone

Classic Touch works with the regular LAN HTTP URL. Motion Steering and Phone + Keyboard use browser orientation sensors and require a trusted HTTPS origin. Tap a motion mode, allow sensor access if prompted, and hold the phone upright and still in landscape. The controller sets its steering center automatically once the readings are stable. **Calibrate** remains available to reset the center manually. Switch to Classic Touch if the browser cannot provide motion data. Phone + Keyboard assigns only steering to the phone. The PC keeps its existing rebinding options, with additional default keys Y for horn, K for wipers and P for dashboard view.

To serve trusted LAN HTTPS, place a TLS reverse proxy on the Windows PC. In the Mobile Controller Service prefab, set **Secure Controller Origin** to the exact HTTPS address you will open on the phone, including the port if it is not 443. Unity will then listen on loopback only using its existing service port. Forward the whole site to Unity, retain the browser's Origin header, and set the backend Host header to the loopback address and Unity port. The certificate must cover the host or IP entered in Unity. This is an optional deployment step. The project has no bundled proxy or certificate.

Example for a PC at 192.168.1.140 and Unity's default port, using a separately installed Caddy instance:

```caddyfile
https://192.168.1.140:18443 {
    tls internal
    reverse_proxy 127.0.0.1:18765 {
        header_up Host 127.0.0.1:18765
    }
}
```

Use `https://192.168.1.140:18443` in the prefab for this example. If the proxy uses its own local CA, install only that CA's public root certificate on your test iPhone and enable full trust in **Settings → General → About → Certificate Trust Settings**. Leave the CA and server private keys on the PC. For device accessibility, the private-network firewall rule applies to the proxy process and its HTTPS port. Confirm that Safari opens the address without a certificate warning before scanning a fresh QR. See [Apple's certificate trust instructions](https://support.apple.com/en-us/102390).

## Physical-device and Windows player checks

- Start the Windows player, scan from a phone on the same network, and approve on the PC. Check the device, latency, live speed, and gear readout.
- Hold BRAKE with one finger and drag the selector from P to D with another. Try the same change without BRAKE and check that the knob returns to P.
- Turn the wheel while holding GAS. Release just GAS and check that steering remains active until the steering finger releases. Check the horn, dashboard hold, mirrors, signals, parking brake, wipers, and headlights.
- Move the browser to the background or switch off its Wi-Fi while holding GAS. Check that throttle and horn release, braking begins, and gear, engine, and mission remain intact. Restore the connection and release all touches before driving again. Switch to Keyboard from Settings and verify keyboard input.
- Repeat the above on the phone browsers you plan to support. The Editor and Chrome touch emulation were used during development. Physical-device scanning, real Wi-Fi interruption, and the Windows player were reserved for hardware and build testing.

