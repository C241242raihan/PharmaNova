(function () {
    "use strict";

    // পুরোনো কোনো পেজে .select2() কল করা থাকলেও যেন এরর না আসে
    if (window.jQuery && !window.jQuery.fn.select2) {
        window.jQuery.fn.select2 = function () {
            return this;
        };
    }

    function shouldEnhance(select) {
        if (!select || select.tagName !== "SELECT") return false;
        if (select.multiple) return false;
        if (select.dataset.noSearch === "true") return false;
        if (select.dataset.ssEnhanced === "true") return false;
        if (select.closest(".grid-pager") || select.classList.contains("grid-page-size")) return false;

        return true;
    }

    function enhanceSelect(select) {
        if (!shouldEnhance(select)) return;
        select.dataset.ssEnhanced = "true";

        const wrap = document.createElement("div");
        wrap.className = "pn-ss-wrap";
        if (select.disabled) wrap.classList.add("pn-ss-disabled");

        const control = document.createElement("div");
        control.className = "pn-ss-control";

        const icon = document.createElement("span");
        icon.className = "pn-ss-icon";
        icon.textContent = "🔍";

        const input = document.createElement("input");
        input.type = "text";
        input.className = "pn-ss-input";
        input.autocomplete = "off";

        const clearBtn = document.createElement("button");
        clearBtn.type = "button";
        clearBtn.className = "pn-ss-clear";
        clearBtn.title = "Clear search";
        clearBtn.textContent = "×";

        const toggleBtn = document.createElement("button");
        toggleBtn.type = "button";
        toggleBtn.className = "pn-ss-toggle";
        toggleBtn.title = "Toggle list";
        toggleBtn.innerHTML = '<span class="pn-ss-arrow">▼</span>';

        const menu = document.createElement("div");
        menu.className = "pn-ss-menu";

        control.appendChild(icon);
        control.appendChild(input);
        control.appendChild(clearBtn);
        control.appendChild(toggleBtn);
        wrap.appendChild(control);
        wrap.appendChild(menu);

        select.style.display = "none";
        select.parentNode.insertBefore(wrap, select.nextSibling);

        let highlightedIndex = -1;
        let isFiltering = false;

        function getSelectedText() {
            const opt = select.options[select.selectedIndex];
            return opt ? opt.text.trim() : "";
        }

        function syncInputWithSelect() {
            wrap.classList.toggle("pn-ss-disabled", !!select.disabled);
            const text = getSelectedText();
            if (select.value === "" || (select.selectedIndex <= 0 && select.options[0]?.value === "")) {
                input.value = "";
                input.placeholder = text || "Search or select...";
            } else {
                input.value = text;
                input.placeholder = "Search or select...";
            }
            wrap.classList.remove("has-query");
            isFiltering = false;
        }

        function renderOptions(filterText) {
            menu.innerHTML = "";
            highlightedIndex = -1;
            const query = (filterText || "").toLowerCase().trim();
            const items = [];

            Array.from(select.options).forEach((opt, idx) => {
                if (opt.disabled && opt.value === "") return;
                const label = opt.text.trim();
                if (!query || label.toLowerCase().includes(query)) {
                    items.push({ opt, idx, label });
                }
            });

            if (items.length === 0) {
                const empty = document.createElement("div");
                empty.className = "pn-ss-empty";
                empty.textContent = "No matching option found";
                menu.appendChild(empty);
                return;
            }

            items.forEach((item, listIdx) => {
                const div = document.createElement("div");
                div.className = "pn-ss-item";
                if (select.selectedIndex === item.idx) {
                    div.classList.add("selected");
                }
                div.textContent = item.label;

                div.addEventListener("mousedown", function (e) {
                    e.preventDefault();
                    selectOption(item.idx);
                });

                div.addEventListener("mouseenter", function () {
                    setHighlight(listIdx);
                });

                menu.appendChild(div);
            });
        }

        function setHighlight(index) {
            const nodes = menu.querySelectorAll(".pn-ss-item");
            nodes.forEach((n) => n.classList.remove("active"));
            if (index >= 0 && index < nodes.length) {
                highlightedIndex = index;
                nodes[index].classList.add("active");
                nodes[index].scrollIntoView({ block: "nearest" });
            }
        }

        function openMenu(showAll) {
            document.querySelectorAll(".pn-ss-wrap.open").forEach((el) => {
                if (el !== wrap) el.classList.remove("open");
            });
            wrap.classList.add("open");
            renderOptions(showAll ? "" : (isFiltering ? input.value : ""));
        }

        function closeMenu() {
            wrap.classList.remove("open");
            syncInputWithSelect();
        }

        function selectOption(optionIndex) {
            select.selectedIndex = optionIndex;
            select.dispatchEvent(new Event("change", { bubbles: true }));
            closeMenu();
        }

        input.addEventListener("focus", function () {
            input.select();
            openMenu(true);
        });

        input.addEventListener("input", function () {
            isFiltering = true;
            if (input.value.trim().length > 0) {
                wrap.classList.add("has-query");
            } else {
                wrap.classList.remove("has-query");
            }
            openMenu(false);
        });

        input.addEventListener("keydown", function (e) {
            const nodes = menu.querySelectorAll(".pn-ss-item");
            if (e.key === "ArrowDown") {
                e.preventDefault();
                if (!wrap.classList.contains("open")) openMenu(true);
                setHighlight(Math.min(highlightedIndex + 1, nodes.length - 1));
            } else if (e.key === "ArrowUp") {
                e.preventDefault();
                setHighlight(Math.max(highlightedIndex - 1, 0));
            } else if (e.key === "Enter") {
                if (wrap.classList.contains("open") && highlightedIndex >= 0 && nodes[highlightedIndex]) {
                    e.preventDefault();
                    nodes[highlightedIndex].dispatchEvent(new MouseEvent("mousedown"));
                }
            } else if (e.key === "Escape") {
                closeMenu();
                input.blur();
            }
        });

        clearBtn.addEventListener("click", function () {
            input.value = "";
            isFiltering = true;
            wrap.classList.remove("has-query");
            input.focus();
            openMenu(true);
        });

        toggleBtn.addEventListener("click", function () {
            if (wrap.classList.contains("open")) {
                closeMenu();
            } else {
                input.focus();
                openMenu(true);
            }
        });

        document.addEventListener("click", function (e) {
            if (!wrap.contains(e.target)) {
                if (wrap.classList.contains("open")) closeMenu();
            }
        });

        select.addEventListener("change", syncInputWithSelect);

        const observer = new MutationObserver(function () {
            syncInputWithSelect();
            if (wrap.classList.contains("open")) {
                renderOptions(isFiltering ? input.value : "");
            }
        });
        observer.observe(select, { childList: true, attributes: true, attributeFilter: ["disabled"] });

        syncInputWithSelect();
    }

    function initAll() {
        document.querySelectorAll("select").forEach(enhanceSelect);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initAll);
    } else {
        initAll();
    }

    window.PharmaNovaSelectSearch = { init: initAll, enhance: enhanceSelect };
})();