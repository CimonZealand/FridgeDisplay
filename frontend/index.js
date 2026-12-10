const apiBaseUrl = document.getElementById("app").dataset.apiBaseUrl;
const latestMeasurementUrl = new URL("/api/measurements/latest", apiBaseUrl).href;
const intervalUrl = new URL("/api/interval", apiBaseUrl).href;
const loginUrl = new URL("/api/login/login", apiBaseUrl).href;
const passwordUrl = new URL("/api/login/password", apiBaseUrl).href;
const resetIntervalUrl = new URL("/api/interval/reset", apiBaseUrl).href;
const weatherUrl = new URL("/api/weather", apiBaseUrl).href;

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
            weather: null,
            weatherRequestState: "loading",
            weatherPollTimer: null,
            alarmSilenced: false,
            isAdmin: false,
            adminToken: null,
            loginOpen: false,
            loginForm: { userName: "", password: "" },
            loginError: "",
            showPassword: false,
            passwordOpen: false,
            passwordForm: { oldPassword: "", newPassword: "", repeatPassword: "" },
            passwordError: "",
            sessionTimer: null,

            // De tre nedenstående værdier gemmer alarmens tilstand
            alarmSilenced: false,
            alarmSnoozed: false,
            alarmSnoozeTimer: null,
            alarmSnoozeSecondsRemaining: 0
        };
    },
    computed: {
        weatherTime() {
            if (!this.weather || !this.weather.timestamp) {
                return "";
            }

            const date = this.weather.timestamp.slice(0, 10);
            const time = this.weather.timestamp.slice(11, 16);

            return date.split("-").reverse().join("-") + " kl. " + time;
        },
        weatherDescription() {
            if (!this.weather) {
                return "";
            }
            const descriptions = {
                0: "Klart",
                1: "Mest klart",
                2: "Delvist skyet",
                3: "Overskyet",
                45: "Tåge",
                48: "Rimtåge",
                51: "Finregn",
                53: "Finregn",
                55: "Kraftig finregn",
                56: "Frysende finregn",
                57: "Frysende finregn",
                61: "Let regn",
                63: "Regn",
                65: "Kraftig regn",
                66: "Frysende regn",
                67: "Frysende regn",
                71: "Let sne",
                73: "Sne",
                75: "Kraftig sne",
                77: "Snekorn",
                80: "Lette regnbyger",
                81: "Regnbyger",
                82: "Kraftige regnbyger",
                85: "Snebyger",
                86: "Kraftige snebyger",
                95: "Torden",
                96: "Torden med hagl",
                99: "Torden med kraftige hagl"
            };

            return descriptions[this.weather.weatherCode] ?? "Ukendt vejrtilstand";
        },
        weatherIcon() {
            if (!this.weather) {
                return "";
            }

            const code = this.weather.weatherCode;

            if (code === 0 || code === 1) return "☀";
            if (code === 2) return "⛅";
            if (code === 3) return "☁";
            if (code === 45 || code === 48) return "🌫";
            if (code >= 51 && code <= 67) return "🌧";
            if (code >= 71 && code <= 77) return "❄";
            if (code >= 80 && code <= 82) return "🌦";
            if (code === 85 || code === 86) return "❄";
            if (code >= 95 && code <= 99) return "⛈";

            return "";
        },
        temperature() {
            return this.measurement?.temperature;
        },
        humidity() {
            return this.measurement?.humidity;
        },
        measurementSource() {
            return this.measurement?.isTestData === true ? "Testdata" : null;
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
        },
        alarmSnoozeCountdown() {
            const minutes = Math.floor(this.alarmSnoozeSecondsRemaining / 60);
            const seconds = this.alarmSnoozeSecondsRemaining % 60;

            return `${minutes}:${String(seconds).padStart(2, "0")}`;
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
        this.refreshWeather();
        this.weatherPollTimer = window.setInterval(() => this.refreshWeather(), 30 * 60 * 1000);
    },
    beforeUnmount() {
        window.clearInterval(this.pollTimer);
        window.clearInterval(this.weatherPollTimer);
        window.clearTimeout(this.sessionTimer);
        this.clearAlarmSnooze();
        this.stopAlarmSound();
    },

    // Holder øje med ændringer i summaryStatus.level. Det er den samlede status, 
    // som kan være for eksempel "optimal", "warning" eller "alarm".
    watch: {
        "summaryStatus.level"(newLevel, oldLevel) {
            // Når status går ind i alarm, starter vi alarmlyden og nulstiller snooze-tilstanden.
            if (newLevel === "alarm" && oldLevel !== "alarm") {
                this.alarmSilenced = false;
                this.clearAlarmSnooze();
                this.startAlarmSound();
            }
            // Når status går ud af alarm, stopper vi alarmlyden og nulstiller snooze-tilstanden.
            if (oldLevel === "alarm" && newLevel !== "alarm") {
                this.stopAlarmSound();
                this.alarmSilenced = false;
                this.clearAlarmSnooze();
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
            this.loginError = "";
            this.showPassword = false;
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
                this.loginError = "";
                this.intervalSaveMessage = "";
                this.sessionTimer = window.setTimeout(() => this.sessionExpired(), 30 * 60 * 1000);
            } catch (error) {
                this.loginForm.password = "";
                if (error.response?.status === 401) {
                    this.loginError = "Forkert brugernavn eller adgangskode.";
                } else {
                    this.loginError = "Kunne ikke logge ind. Prøv igen senere.";
                }
            }
        },

        openPasswordEditor() {
            this.passwordForm = { oldPassword: "", newPassword: "", repeatPassword: "" };
            this.passwordError = "";
            this.passwordOpen = true;
        },
        closePasswordEditor() {
            this.passwordOpen = false;
        },
        async changePassword() {
            if (this.passwordForm.newPassword !== this.passwordForm.repeatPassword) {
                this.passwordError = "De to nye adgangskoder er ikke ens.";
                return;
            }

            try {
                await axios.put(passwordUrl, {
                    userName: "admin",
                    oldPassword: this.passwordForm.oldPassword,
                    newPassword: this.passwordForm.newPassword
                }, {
                    headers: { Authorization: `Bearer ${this.adminToken}` }
                });
                this.passwordOpen = false;
                this.intervalSaveMessage = "Adgangskoden er ændret.";
            } catch (error) {
                if (error.response?.status === 401) {
                    this.passwordError = "Den nuværende adgangskode er forkert.";
                } else {
                    this.passwordError = "Adgangskoden kunne ikke ændres. Prøv igen.";
                }
            }
        },

        logout() {
            window.clearTimeout(this.sessionTimer);
            this.isAdmin = false;
            this.adminToken = null;
            this.intervalDraft = null;
            this.passwordOpen = false;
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


        // Stopper lyden for den aktuelle alarm og annullerer en eventuel pause-timer. 
        // Alarmstatus vises stadig. Lyden kan genstarte, når status først forlader alarm og 
        // senere går tilbage til alarm.
        stopAlarmForCurrentIncident() {
            this.alarmSilenced = true;
            this.clearAlarmSnooze();
            this.stopAlarmSound();
        },

        // Stopper lyden for den aktuelle alarm i 5 minutter. 
        // Hvis alarmen stadig er aktiv efter 5 minutter, genstarter lyden.
        snoozeAlarm() {
            if (this.summaryStatus.level !== "alarm" || this.alarmSilenced) return;

            // Et nyt klik nulstiller nedtællingen til fem minutter.
            window.clearInterval(this.alarmSnoozeTimer);

            this.alarmSnoozed = true;

            // Ret tiden på denne senere så det bliver 5 minutter.
            // Den er sat til 5 sekunder nu for at gøre det nemmere at teste.
            this.alarmSnoozeSecondsRemaining = 5 * 1;
            this.stopAlarmSound();

            this.alarmSnoozeTimer = window.setInterval(() => {
                this.alarmSnoozeSecondsRemaining--;

                if (this.alarmSnoozeSecondsRemaining <= 0) {
                    this.clearAlarmSnooze();

                    if (this.summaryStatus.level === "alarm" && !this.alarmSilenced) {
                        this.startAlarmSound();
                    }
                }
            }, 1000);
        },

        clearAlarmSnooze() {
            window.clearInterval(this.alarmSnoozeTimer);
            this.alarmSnoozeTimer = null;
            this.alarmSnoozed = false;
            this.alarmSnoozeSecondsRemaining = 0;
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
        async refreshWeather() {
            try {
                const { data } = await axios.get(weatherUrl, { timeout: 15000 });
                this.weather = data;
                this.weatherRequestState = "ready";
            } catch (error) {
                this.weather = null;
                this.weatherRequestState = "error";
            }
        },
        async refreshWeather() {
            try {
                const { data } = await axios.get(weatherUrl, { timeout: 15000 });
                this.weather = data;
                this.weatherRequestState = "ready";
            } catch (error) {
                this.weather = null;
                this.weatherRequestState = "error";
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