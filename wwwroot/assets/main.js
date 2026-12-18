document.addEventListener("DOMContentLoaded", function () {
    const toggleBtn = document.getElementById("userMenuToggle");
    const dropdown = document.getElementById("userDropdownMenu");

    if (toggleBtn && dropdown) {
        toggleBtn.addEventListener("click", function (e) {
            e.stopPropagation();
            dropdown.classList.toggle("show");
        });

        document.addEventListener("click", function () {
            dropdown.classList.remove("show");
        });
    }
});
