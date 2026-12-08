"use strict";

// Everything is served by the API itself, so a relative URL keeps this
// client fully local - no CDN and no hard-coded host/port.
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hub")
    .withAutomaticReconnect()
    .configureLogging(signalR.LogLevel.Warning)
    .build();

let lastVersion = 0;
let currentDevices = [];

// Data-file devices are polled every second, so a new snapshot arrives about
// once a second and the list is rebuilt each time. Values typed into a row's
// inputs are kept here (keyed by guid + field) so a push does not wipe them.
const drafts = new Map();
let lastDeviceKey = "";

// Discriminator -> label used for the data-file device types.
const dataFileTypes = {
    lights: "Lights",
    stereoSpeaker: "StereoSpeaker",
    projector: "Projector",
    airConditioner: "AirConditioner",
    motionSensor: "MotionSensor"
};

const statusBadge = document.getElementById("connectionStatus");
const versionLabel = document.getElementById("version");
const sourceLabel = document.getElementById("lastSource");
const deviceList = document.getElementById("deviceList");
const logPanel = document.getElementById("log");

function log(message) {
    const time = new Date().toLocaleTimeString();
    logPanel.textContent += `[${time}] ${message}\n`;
    logPanel.scrollTop = logPanel.scrollHeight;
}

function setStatus(text, cssClass) {
    statusBadge.textContent = text;
    statusBadge.className = `badge ${cssClass}`;
}

// The typed hub declares DevicesChanged(); the API's camelCase JSON policy
// puts that method on the wire as "devicesChanged".
connection.on("devicesChanged", (snapshot) => renderSnapshot(snapshot, "SignalR push"));

connection.onreconnecting(() => setStatus("Reconnecting", "reconnecting"));
connection.onreconnected(() => {
    setStatus("Connected", "connected");
    log("SignalR connection restored.");
});
connection.onclose(() => setStatus("Disconnected", "disconnected"));

async function start() {
    try {
        await connection.start();
        setStatus("Connected", "connected");
        log("Connected to /hub - waiting for the initial snapshot from the server.");
    } catch (error) {
        setStatus("Disconnected", "disconnected");
        log(`Connection failed: ${error.message}`);
    }
}

// Creates an input whose value survives snapshot rebuilds while it is being edited.
function draftInput(device, field, value, attributes) {
    const key = `${device.guid}:${field}`;
    const input = document.createElement("input");
    Object.assign(input, attributes);
    input.dataset.draftKey = key;
    input.value = drafts.has(key) ? drafts.get(key) : (value ?? "");
    input.addEventListener("input", () => drafts.set(key, input.value));
    return input;
}

function clearDrafts(guid) {
    for (const key of [...drafts.keys()]) {
        if (key.startsWith(`${guid}:`)) drafts.delete(key);
    }
}

function formatNumber(value, digits = 1) {
    return typeof value === "number" ? value.toFixed(digits) : "-";
}

// The status pill and the last reading line shared by every data-file device.
function appendReading(info, nameLine, device) {
    const status = device.status ?? "Ok";
    const pill = document.createElement("span");
    pill.className = `device-status ${status.toLowerCase()}`;
    pill.textContent = status;
    nameLine.append(pill);

    const line = document.createElement("span");
    line.className = "device-reading";
    const reading = device.lastReading;

    if (!reading) {
        line.textContent = "No reading yet";
    } else if (reading.status === "Fault") {
        line.classList.add("fault");
        line.textContent = `Fault: ${reading.detail ?? "unknown error"}`;
    } else {
        const time = new Date(reading.timestamp).toLocaleTimeString();
        line.textContent = `Last reading ${formatNumber(reading.value)} ${reading.unit} at ${time} (${reading.status})`;
    }

    info.append(line);
}

function appendProps(info, text) {
    const props = document.createElement("span");
    props.className = "device-props";
    props.textContent = text;
    info.append(props);
}

function renderSnapshot(snapshot, source) {
    lastVersion = snapshot.version ?? 0;
    currentDevices = snapshot.devices ?? [];
    versionLabel.textContent = lastVersion;
    sourceLabel.textContent = source;

    // Remember which input had focus so it can be focused again after the rebuild.
    const focused = document.activeElement?.dataset?.draftKey;
    const selection = focused
        ? [document.activeElement.selectionStart, document.activeElement.selectionEnd]
        : null;

    // Forget drafts of devices that no longer exist.
    const liveGuids = new Set(currentDevices.map(d => d.guid));
    for (const key of [...drafts.keys()]) {
        if (!liveGuids.has(key.split(":")[0])) drafts.delete(key);
    }

    deviceList.replaceChildren();

    if (!snapshot.devices || snapshot.devices.length === 0) {
        const empty = document.createElement("li");
        empty.className = "empty";
        empty.textContent = "No devices registered yet.";
        deviceList.appendChild(empty);
        return;
    }

    for (const device of snapshot.devices) {
        const row = document.createElement("li");
        if (device.$type in dataFileTypes) row.className = "lights";

        const info = document.createElement("div");
        info.className = "device-info";

        const name = document.createElement("span");
        name.className = "device-name";
        name.textContent = device.name ?? device.$type ?? "Device";

        if (device.$type === "lights") {
            // The list is rebuilt from every snapshot push, so the swatch is
            // recreated from the latest RGB values on each SignalR update.
            const nameLine = document.createElement("div");
            nameLine.className = "device-name-line";

            const swatch = document.createElement("span");
            swatch.className = "rgb-swatch";
            swatch.title = `RGB ${device.red}, ${device.green}, ${device.blue}`;
            swatch.style.backgroundColor =
                `rgb(${device.red}, ${device.green}, ${device.blue})`;

            nameLine.append(swatch, name);
            info.append(nameLine);
        } else {
            const nameLine = document.createElement("div");
            nameLine.className = "device-name-line";
            nameLine.append(name);
            info.append(nameLine);
        }

        const id = document.createElement("span");
        id.className = "device-id";
        id.textContent = device.guid.substring(0, 8);

        info.append(id);

        if (device.$type in dataFileTypes) {
            appendReading(info, info.querySelector(".device-name-line"), device);
        }

        const controls = document.createElement("div");
        controls.className = "device-controls";

        if (device.$type === "helloDevice") {
            const input = draftInput(device, "message", device.message, {
                type: "text", className: "device-input"
            });
            input.setAttribute("aria-label", `Message for device ${device.guid}`);

            const setButton = document.createElement("button");
            setButton.className = "small";
            setButton.textContent = "Set";
            setButton.addEventListener("click", () => {
                drafts.delete(`${device.guid}:message`);
                sendMessages({ [device.guid]: input.value }, `Set ${device.guid.substring(0, 8)}`);
            });

            controls.append(input, setButton);
        } else if (device.$type === "lights") {
            appendProps(info,
                `brightness ${formatNumber(device.brightness)}% ` +
                `(range ${device.minimumBrightness}-${device.maximumBrightness}) · ` +
                `RGB ${device.red},${device.green},${device.blue} · ` +
                `dimmed: ${device.isDimmed ? "yes" : "no"}`);

            const rgbInputs = {};
            for (const channel of ["red", "green", "blue"]) {
                const input = draftInput(device, channel, device[channel], {
                    type: "number", min: "0", max: "255", className: "rgb-input"
                });
                input.setAttribute("aria-label", `${channel} for device ${device.guid}`);
                rgbInputs[channel] = input;
            }

            const setRgbButton = document.createElement("button");
            setRgbButton.className = "small";
            setRgbButton.textContent = "Set RGB";
            setRgbButton.addEventListener("click", () => {
                const channels = {
                    red: rgbInputs.red.value,
                    green: rgbInputs.green.value,
                    blue: rgbInputs.blue.value
                };
                clearDrafts(device.guid);
                setLightsRGB(device.guid, channels);
            });

            controls.append(rgbInputs.red, rgbInputs.green, rgbInputs.blue, setRgbButton);
        } else if (device.$type === "stereoSpeaker") {
            appendProps(info,
                `${device.position} · volume ${formatNumber(device.volume)}% ` +
                `(max ${formatNumber(device.maxVolume, 0)}%) · balance ${formatNumber(device.balance)}`);
        } else if (device.$type === "projector") {
            appendProps(info,
                `power: ${device.powerOn ? "on" : "off"} · brightness ${formatNumber(device.brightness)}% · ` +
                `focus ${formatNumber(device.focus, 0)} · ` +
                `keystone ${formatNumber(device.keystoneHorizontal, 0)}°/${formatNumber(device.keystoneVertical, 0)}°`);
        } else if (device.$type === "airConditioner") {
            appendProps(info,
                `room ${formatNumber(device.temperature)} °C · target ${formatNumber(device.targetTemperature)} °C · ` +
                `mode ${device.mode}`);
        } else if (device.$type === "motionSensor") {
            const seats = device.occupiedSeats ?? [];
            appendProps(info,
                seats.length === 0 ? "No seats occupied" : `Occupied seats: ${seats.join(", ")}`);
        } else {
            const label = document.createElement("span");
            label.className = "empty";
            label.textContent = `Unsupported type: ${device.$type ?? "unknown"}`;
            controls.append(label);
            log(`Skipping unsupported device type '${device.$type}' (${device.guid}).`);
        }

        // The remove payload needs this device's own discriminator, not a
        // hardcoded one, otherwise Lights cannot be removed from the UI.
        const removeButton = document.createElement("button");
        removeButton.className = "small danger";
        removeButton.textContent = "Remove";
        removeButton.title = `Remove device ${device.guid}`;
        removeButton.addEventListener("click", () => removeDevice(device));
        controls.append(removeButton);

        row.append(info, controls);
        deviceList.appendChild(row);
    }

    if (focused) {
        const again = deviceList.querySelector(`[data-draft-key="${CSS.escape(focused)}"]`);
        if (again) {
            again.focus();
            if (selection && again.type === "text") again.setSelectionRange(...selection);
        }
    }

    // Readings arrive every second, so only log when the device list itself
    // changes (or when the user polled by hand) to keep the log readable.
    const deviceKey = currentDevices.map(d => d.guid).join(",");
    if (deviceKey !== lastDeviceKey || source === "poll") {
        lastDeviceKey = deviceKey;
        log(`Snapshot v${lastVersion} received via ${source} (${snapshot.devices.length} device(s)).`);
    }
}

function newRequestId() {
    return crypto.randomUUID ? crypto.randomUUID() : String(Date.now());
}

async function postJson(url, body, label) {
    try {
        const response = await fetch(url, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ requestId: newRequestId(), ...body })
        });

        const result = await response.json();

        if (response.ok && result.success) {
            log(`${label}: OK (requestId ${result.requestId}).`);
        } else {
            log(`${label}: FAILED (${response.status}) - ${result.error ?? "unknown error"}.`);
        }
    } catch (error) {
        log(`${label}: request error - ${error.message}`);
    }
}

async function createDevice() {
    const message = document.getElementById("createMessage").value;
    await postJson("/api/devices/create", { payload: { $type: "helloDevice", message } }, "Create device");
}

// Empty means "use the device default"; out-of-range values are rejected
// locally so a typo does not silently become a different colour.
function readOptionalNumber(id, max) {
    const raw = document.getElementById(id).value.trim();
    if (raw === "") return null;
    const value = Number(raw);
    if (!Number.isInteger(value) || value < 0 || value > max) {
        log(`${id} must be a whole number between 0 and ${max}.`);
        return NaN;
    }
    return value;
}

async function createLights() {
    const payload = {
        $type: "lights",
        minimumBrightness: readOptionalNumber("createMinBrightness", 100),
        maximumBrightness: readOptionalNumber("createMaxBrightness", 100),
        red: readOptionalNumber("createRed", 255),
        green: readOptionalNumber("createGreen", 255),
        blue: readOptionalNumber("createBlue", 255)
    };
    if (Object.values(payload).some(value => Number.isNaN(value))) return;

    await postJson("/api/devices/create", { payload }, "Create Lights");
}

function readOptionalDecimal(id, min, max) {
    const raw = document.getElementById(id).value.trim();
    if (raw === "") return null;
    const value = Number(raw);
    if (!Number.isFinite(value) || value < min || value > max) {
        log(`${id} must be a number between ${min} and ${max}.`);
        return NaN;
    }
    return value;
}

async function createSpeaker() {
    const payload = {
        $type: "stereoSpeaker",
        position: document.getElementById("createSpeakerPosition").value,
        maxVolume: readOptionalDecimal("createSpeakerMaxVolume", 0, 100)
    };
    if (Number.isNaN(payload.maxVolume)) return;

    await postJson("/api/devices/create", { payload }, `Create ${payload.position} speaker`);
}

async function createAirConditioner() {
    const targetTemperature = readOptionalDecimal("createAcTarget", 0, 40);
    if (Number.isNaN(targetTemperature)) return;

    await postJson(
        "/api/devices/create",
        { payload: { $type: "airConditioner", targetTemperature } },
        "Create AirConditioner"
    );
}

async function createSimpleDevice($type) {
    await postJson("/api/devices/create", { payload: { $type } }, `Create ${dataFileTypes[$type]}`);
}

async function removeDevice(device) {
    await postJson(
        "/api/devices/remove",
        { payload: { $type: device.$type, guid: device.guid } },
        `Remove ${device.guid.substring(0, 8)}`
    );
}

// Only the channels present in the payload are changed. A blank input is
// omitted, which lets the server leave that channel untouched.
async function setLightsRGB(guid, channels) {
    const payload = { lights: [guid] };
    for (const [name, raw] of Object.entries(channels)) {
        const text = String(raw).trim();
        if (text === "") continue;
        const value = Number(text);
        if (!Number.isInteger(value) || value < 0 || value > 255) {
            log(`${name} must be a whole number between 0 and 255.`);
            return;
        }
        payload[name] = value;
    }

    await postJson(
        "/api/commands/set-lights-rgb",
        { payload },
        `Set RGB ${guid.substring(0, 8)}`
    );
}

async function sendMessages(messages, label) {
    await postJson(
        "/api/commands/set-message",
        { payload: { messages } },
        label
    );
}

async function setMessage() {
    const message = document.getElementById("setMessage").value;
    const messages = {};
    for (const device of currentDevices) {
        if (device.$type !== "helloDevice") continue;
        messages[device.guid] = message;
    }

    if (Object.keys(messages).length === 0) {
        log("No HelloDevices to update yet - create one first.");
        return;
    }

    await sendMessages(messages, "Set all messages");
}

async function printMessages() {
    log("Print messages: sending request...");
    await postJson("/api/commands/print-messages", {}, "Print messages");
}

async function checkChanges() {
    try {
        const response = await fetch(`/api/devices?since=${lastVersion}`, {
            headers: { Accept: "application/json" }
        });

        if (response.status === 304) {
            log(`Poll since v${lastVersion}: 304 Not Modified - nothing changed.`);
            return;
        }

        if (!response.ok) {
            log(`Poll failed with status ${response.status}.`);
            return;
        }

        renderSnapshot(await response.json(), "poll");
    } catch (error) {
        log(`Poll request error - ${error.message}`);
    }
}

document.getElementById("createButton").addEventListener("click", createDevice);
document.getElementById("createLightsButton").addEventListener("click", createLights);
document.getElementById("createSpeakerButton").addEventListener("click", createSpeaker);
document.getElementById("createAcButton").addEventListener("click", createAirConditioner);
document.getElementById("createProjectorButton").addEventListener("click", () => createSimpleDevice("projector"));
document.getElementById("createMotionSensorButton").addEventListener("click", () => createSimpleDevice("motionSensor"));
document.getElementById("setButton").addEventListener("click", setMessage);
document.getElementById("printButton").addEventListener("click", printMessages);
document.getElementById("checkButton").addEventListener("click", checkChanges);

start();
