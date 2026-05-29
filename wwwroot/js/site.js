// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Auto-refresh the dashboard and assignments list so admin and user screens stay aligned.
document.addEventListener("DOMContentLoaded", () => {
    const refreshablePaths = new Set(["/", "/Assignments", "/Reports"]);
    const path = window.location.pathname.replace(/\/$/, "") || "/";

    if (!refreshablePaths.has(path)) {
        return;
    }

    window.setInterval(() => {
        window.location.reload();
    }, 20000);
});
