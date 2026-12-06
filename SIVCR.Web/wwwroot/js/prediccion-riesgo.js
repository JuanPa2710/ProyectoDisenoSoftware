(() => {
    const form = document.getElementById("prediccion-form");
    if (!form) return;

    const provincia = form.elements.namedItem("Provincia");
    const ruta = form.elements.namedItem("Ruta");
    const desde = form.elements.namedItem("KmDesde");
    const hasta = form.elements.namedItem("KmHasta");
    const carga = document.getElementById("prediccion-loading");
    const url = form.dataset.opcionesUrl;
    let request = null;

    const llenar = (select, placeholder, items, actual) => {
        select.replaceChildren(new Option(placeholder, ""));
        for (const { value, text } of items) select.add(new Option(text, value));
        select.value = items.some(i => String(i.value) === String(actual)) ? actual : "";
    };

    const cargar = async () => {
        request?.abort();
        request = new AbortController();
        const params = new URLSearchParams();
        if (provincia.value) params.set("provincia", provincia.value);
        if (ruta.value) params.set("ruta", ruta.value);

        try {
            const resp = await fetch(`${url}?${params}`, { signal: request.signal, headers: { Accept: "application/json" } });
            if (!resp.ok) throw new Error("No fue posible cargar las opciones del tramo.");
            const datos = await resp.json();

            llenar(ruta, "Seleccione", datos.rutas.map(r => ({ value: r.codigo, text: r.nombre })), ruta.value || ruta.dataset.current);
            const kms = datos.kilometros.map(k => ({ value: k, text: String(k) }));
            llenar(desde, "—", kms, desde.value || desde.dataset.current);
            llenar(hasta, "—", kms, hasta.value || hasta.dataset.current);

            ruta.disabled = !provincia.value;
            desde.disabled = hasta.disabled = !ruta.value;
        } catch (error) {
            if (error.name !== "AbortError") form.dataset.opcionesError = error.message;
        }
    };

    provincia.addEventListener("change", () => {
        ruta.value = ""; ruta.dataset.current = "";
        desde.value = hasta.value = ""; desde.dataset.current = hasta.dataset.current = "";
        cargar();
    });

    ruta.addEventListener("change", () => {
        desde.value = hasta.value = ""; desde.dataset.current = hasta.dataset.current = "";
        cargar();
    });

    form.addEventListener("submit", (e) => {
        // Validación cliente: km final > km inicial
        hasta.setCustomValidity("");
        if (desde.value && hasta.value && Number(hasta.value) <= Number(desde.value))
            hasta.setCustomValidity("El km final debe ser mayor que el km inicial.");
        if (!form.checkValidity()) {
            e.preventDefault();
            form.reportValidity();
            return;
        }
        form.setAttribute("aria-busy", "true");
        if (carga) carga.hidden = false;
        document.body.classList.add("dashboard-is-loading");
    });

    cargar();
})();
