// @ts-nocheck
(function () {
    var root = document.getElementById("usersGridRoot");
    var pharmaGrid = window["PharmaGrid"];

    if (!root) {
        console.error("usersGridRoot element not found.");
        return;
    }

    if (!pharmaGrid) {
        console.error("PharmaGrid is not loaded. Check _GridScripts.cshtml.");
        return;
    }

    var fmt = pharmaGrid.fmt;
    var actions = [];

    var canEdit = root.dataset.canEdit === "true";
    var canDelete = root.dataset.canDelete === "true";

    var editUrl = root.dataset.editUrl;
    var toggleUrl = root.dataset.toggleUrl;
    var deleteUrl = root.dataset.deleteUrl;
    var dataUrl = root.dataset.url;

    if (canEdit) {
        actions.push({
            key: "edit",
            label: "Edit",
            cls: "btn-outline-primary",
            href: editUrl + "/__ID__"
        });

        actions.push({
            key: "toggle",
            label: function (r) {
                return r.isActive ? "Disable" : "Enable";
            },
            cls: "btn-outline-warning",
            post: toggleUrl + "/__ID__",
            show: function (r) {
                return !r.isSelf;
            },
            confirm: function (r) {
                return r.isActive
                    ? "Disable this user? The user will be signed out."
                    : "Enable this user?";
            }
        });
    }

    if (canDelete) {
        actions.push({
            key: "delete",
            label: "Delete",
            cls: "btn-outline-danger",
            post: deleteUrl + "/__ID__",
            show: function (r) {
                return !r.isSelf;
            },
            confirm: function () {
                return "Delete this user permanently?";
            }
        });
    }

    pharmaGrid.create({
        element: "#grid",
        url: dataUrl,

        searchInput: "#gridSearch",
        clearButton: "#gridSearchClear",
        errorBox: "#gridError",

        pageSize: 10,

        initialSort: [
            { column: "fullName", dir: "asc" }
        ],

        actionsWidth: 250,
        actions: actions,

        columns: [
            { title: "Full Name", field: "fullName", minWidth: 160, formatter: fmt.bold },
            { title: "Username", field: "username", minWidth: 130 },
            { title: "Email", field: "email", minWidth: 200, formatter: fmt.text },
            { title: "Role", field: "roleName", minWidth: 130 },
            { title: "Status", field: "isActive", width: 110, formatter: fmt.status },
            { title: "Last Login", field: "lastLoginAt", minWidth: 190, formatter: fmt.dateTime }
        ]
    });
})();