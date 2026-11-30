(() => {
    function setTextIfExists(id, value) {
        const el = document.getElementById(id);
        if (el) {
            el.textContent = value;
        }
    }

    function getInputValueOrDefault(id, fallback) {
        const input = document.getElementById(id);
        if (!input || typeof input.value !== "string") {
            return fallback;
        }
        const trimmed = input.value.trim();
        return trimmed.length > 0 ? trimmed : fallback;
    }

    function initVitalsModal() {
        const saveBtn = document.getElementById("saveVitalsBtn");
        if (!saveBtn) return;

        saveBtn.addEventListener("click", () => {
            setTextIfExists("vitalHr", getInputValueOrDefault("inputHr", "72"));
            setTextIfExists("vitalBp", getInputValueOrDefault("inputBp", "120/80"));
            setTextIfExists("vitalSugar", getInputValueOrDefault("inputSugar", "95"));
            setTextIfExists("vitalWeight", getInputValueOrDefault("inputWeight", "64"));
        });
    }

    function initHistorySearch() {
        const searchInput = document.getElementById("pdSearchInput");
        const rows = document.querySelectorAll("#pdHistoryTable tbody tr");
        if (!searchInput || rows.length === 0) return;

        searchInput.addEventListener("input", (event) => {
            const target = event.currentTarget;
            if (!(target instanceof HTMLInputElement)) return;

            const term = target.value.toLowerCase().trim();
            rows.forEach((row) => {
                const text = (row.textContent || "").toLowerCase();
                row.style.display = text.includes(term) ? "" : "none";
            });
        });
    }

    document.addEventListener("DOMContentLoaded", () => {
        initVitalsModal();
        initHistorySearch();
    });
})();