
    (() => {
        const reports = [
            ...document.querySelectorAll(".es-home-event-report")
        ];

        reports.forEach(report => {
            report.addEventListener("toggle", () => {
                if (!report.open) {
                    return;
                }

                reports.forEach(other => {
                    if (other !== report) {
                        other.open = false;
                    }
                });
            });
        });

        const eventId = new URLSearchParams(
            window.location.search
        ).get("eventReport");

        if (!eventId || !/^[a-zA-Z0-9-]{1,64}$/.test(eventId)) {
            return;
        }

        const report = document.getElementById(
            `event-report-${eventId}`
        );

        const archiveSection = document.querySelector(
            "details[data-home-archives]"
        );

        if (!report || !archiveSection) {
            return;
        }

        archiveSection.open = true;
        report.open = true;

        requestAnimationFrame(() => {
            report.scrollIntoView({
                behavior: "auto",
                block: "start"
            });
        });
    })();
