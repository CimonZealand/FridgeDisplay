const apiBaseUrl = document.getElementById("app").dataset.apiBaseUrl;
const latestMeasurementUrl = new URL("/api/measurements/latest", apiBaseUrl).href;
const intervalUrl = new URL("/api/interval", apiBaseUrl).href;
const loginUrl = new URL("/api/login/login", apiBaseUrl).href;
const resetIntervalUrl = new URL("/api/interval/reset", apiBaseUrl).href;

function getReadingStatus(value, minimum, maximum, warningMargin) {
    if (!Number.isFinite(value)) {
        return { level: "neutral", label: "Ingen måling" };
    }

    if (![minimum, maximum, warningMargin].every(Number.isFinite) ||
        minimum > maximum || warningMargin < 0) {
        return { level: "neutral", label: "Grænser mangler" };
    }

    if (value < minimum - warningMargin || value > maximum + warningMargin) {
        return { level: "alarm", label: "Alarm" };
    }

    if (value < minimum || value > maximum) {
        return { level: "warning", label: "Advarsel" };
    }

    return { level: "optimal", label: "Optimal" };
}

function formatInterval(minimum, maximum, unit) {
    if (!Number.isFinite(minimum) || !Number.isFinite(maximum) || minimum > maximum) {
        return null;
    }

    return `${minimum.toLocaleString("da-DK")}–${maximum.toLocaleString("da-DK")} ${unit}`;
}

Vue.createApp({
    data() {
        return {
            measurement: null,
            intervals: null,
            intervalDraft: null,
            intervalSaving: false,
            intervalSaveMessage: "",
            intervalRevision: 0,
            requestState: "loading",
            pollTimer: null,
            alarmSilenced: false,
            isAdmin: false,
            adminToken: null,
            loginOpen: false,
            loginForm: { userName: "", password: "" },
            sessionTimer: null

        };
    },
    computed: {
        temperature() {
            return this.measurement?.temperature;
        },
        humidity() {
            return this.measurement?.humidity;
        },
        measurementSource() {
            const isTestData = this.measurement?.isTestData;
            if (typeof isTestData !== "boolean") {
                return null;
            }

            return isTestData ? "Testdata" : "Måledata";
        },
        lastMeasurementTime() {
            if (!this.measurement) {
                return "Intet tidspunkt endnu";
            }

            const measuredAt = this.measurement.measuredAt;
            if (typeof measuredAt !== "string" || !/(?:Z|[+-]\d{2}:\d{2})$/i.test(measuredAt)) {
                return "Tidspunkt ukendt";
            }

            const date = new Date(measuredAt);
            if (Number.isNaN(date.getTime())) {
                return "Tidspunkt ukendt";
            }

            return date.toLocaleString("da-DK", {
                dateStyle: "short",
                timeStyle: "short",
                timeZone: "Europe/Copenhagen"
            });
        },

        temperatureInterval() {
            return formatInterval(this.intervals?.minTemperature, this.intervals?.maxTemperature, "°C");
        },
        humidityInterval() {
            return formatInterval(this.intervals?.minHumidity, this.intervals?.maxHumidity, "%");
        },
        temperatureStatus() {
            return getReadingStatus(
                this.temperature, this.intervals?.minTemperature, this.intervals?.maxTemperature, 0);
        },
        humidityStatus() {
            return getReadingStatus(
                this.humidity, this.intervals?.minHumidity, this.intervals?.maxHumidity,
                this.intervals?.humidityWarningMargin);
        },
        summaryStatus() {
            if (this.requestState === "loading") {
                return { level: "neutral", label: "Henter måling" };
            }

            if (this.requestState === "error") {
                return { level: "neutral", label: "Kan ikke hente målinger" };
            }

            if (!this.measurement) {
                return { level: "neutral", label: "Måling mangler" };
            }

            if (!this.intervals) {
                return { level: "neutral", label: "Kan ikke hente intervaller" };
            }

            const levels = [this.temperatureStatus.level, this.humidityStatus.level];
            if (levels.includes("alarm")) {
                return { level: "alarm", label: "Alarm" };
            }

            if (levels.includes("warning")) {
                return { level: "warning", label: "Advarsel" };
            }

            if (levels.includes("neutral")) {
                return { level: "neutral", label: "Måling eller grænser mangler" };
            }

            return { level: "optimal", label: "Optimal" };
        }
    },

    mounted() {
        const savedToken = sessionStorage.getItem("adminToken");
        const expires = Number(sessionStorage.getItem("adminExpires"));

        if (savedToken && expires > Date.now()) {
            this.adminToken = savedToken;
            this.isAdmin = true;
            this.sessionTimer = window.setTimeout(() => this.sessionExpired(), expires - Date.now());
        }
        this.refreshDisplay();
        this.pollTimer = window.setInterval(() => this.refreshDisplay(), 10000);
    },
    beforeUnmount() {
        window.clearInterval(this.pollTimer);
    },

    watch: {
        "summaryStatus.level"(newLevel, oldLevel) {
            if (newLevel === "alarm" && oldLevel !== "alarm") {
                this.alarmSilenced = false;
                this.startAlarmSound();
            }
            if (oldLevel === "alarm" && newLevel !== "alarm") {
                this.stopAlarmSound();
                this.alarmSilenced = false;
            }
        }
    },

    methods: {

        startAlarmSound() {
            const audio = this.$refs.alarmAudio;
            if (!audio) return;

            audio.play().catch(error => {
                console.warn("Browseren kunne ikke afspille alarmlyden:", error);
            });
        },

        stopAlarmSound() {
            const audio = this.$refs.alarmAudio;
            if (!audio) return;

            audio.pause();
            audio.currentTime = 0;
        },

        silenceAlarm() {
            this.alarmSilenced = true;
            this.stopAlarmSound();
        },

        openLogin() {
            this.loginForm = { userName: "", password: "" };
            this.loginOpen = true;
        },
        closeLogin() {
            this.loginOpen = false;
        },
        async login() {
            try {
                const response = await axios.post(loginUrl, this.loginForm);
                this.adminToken = response.data.access_token;
                sessionStorage.setItem("adminToken", this.adminToken);
                sessionStorage.setItem("adminExpires", Date.now() + 30 * 60 * 1000);
                this.isAdmin = true;
                this.loginOpen = false;
                this.intervalSaveMessage = "";
                this.sessionTimer = window.setTimeout(() => this.sessionExpired(), 30 * 60 * 1000);
            } catch {
                this.loginForm.password = "";
            }
        },
        logout() {
            window.clearTimeout(this.sessionTimer);
            this.isAdmin = false;
            this.adminToken = null;
            this.intervalDraft = null;
            sessionStorage.removeItem("adminToken");
            sessionStorage.removeItem("adminExpires");

        },

        sessionExpired() {
            this.logout();
            this.intervalSaveMessage = "Din session er udløbet. Log ind igen.";
        },

        async resetIntervals() {
            try {
                const { data } = await axios.post(resetIntervalUrl, null, {
                    headers: { Authorization: `Bearer ${this.adminToken}` }
                });
                this.intervalRevision++;
                this.intervals = data;
            } catch (error) {
                if (error.response?.status === 401) {
                    this.sessionExpired();
                }
            }
        },


        openIntervalEditor() {
            if (!this.intervals || this.intervalSaving) return;

            const { minTemperature, maxTemperature, minHumidity, maxHumidity } = this.intervals;

            this.intervalSaveMessage = "";

            this.intervalDraft = {
                minTemperature,
                maxTemperature,
                minHumidity,
                maxHumidity
            };

            this.$nextTick(() => this.$refs.intervalEditorHeading?.focus());
        },
        closeIntervalEditor() {
            this.intervalDraft = null;
            this.intervalSaveMessage = "";
            this.$nextTick(() => this.$refs.intervalEditorButton?.focus());
        },
        async saveIntervals() {
            if (!this.intervalDraft || this.intervalSaving) return;

            this.intervalSaving = true;
            this.intervalSaveMessage = "";

            try {
                const { data } = await axios.put(intervalUrl, {
                    id: this.intervals?.id ?? 0,
                    ...this.intervalDraft
                }, {
                    timeout: 5000,
                    headers: { Authorization: `Bearer ${this.adminToken}` }
                });

                this.intervalRevision++;
                this.intervals = data;
                this.closeIntervalEditor();
                this.intervalSaveMessage = "Grænserne er gemt.";
            } catch (error) {
                if (error.response?.status === 401) {
                    this.sessionExpired();
                    return;
                }
                const message = error.response?.data;
                this.intervalSaveMessage = typeof message === "string" && message
                    ? message
                    : "Grænserne kunne ikke gemmes.";
            } finally {
                this.intervalSaving = false;
            }
        },
        async refreshDisplay() {
            const revision = this.intervalRevision;
            const [measurementResult, intervalResult] = await Promise.allSettled([
                axios.get(latestMeasurementUrl, { timeout: 5000 }),
                axios.get(intervalUrl, { timeout: 5000 })
            ]);

            if (revision === this.intervalRevision) {
                this.intervals = intervalResult.status === "fulfilled"
                    ? intervalResult.value.data
                    : null;
            }

            if (measurementResult.status === "rejected") {
                this.measurement = null;
                this.requestState = "error";
                return;
            }

            const response = measurementResult.value;
            this.measurement = response.status === 204 ? null : response.data;
            this.requestState = "ready";
        }
    }
}).mount("#app");

