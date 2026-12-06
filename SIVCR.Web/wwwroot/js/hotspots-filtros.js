(() => {
    const form = document.querySelector(".hotspots-filters");
    if (!form) return;

    const carga = document.getElementById("hotspots-loading");
    const provincia = form.elements.namedItem("Provincia");
    const canton = form.elements.namedItem("Canton");
    const distrito = form.elements.namedItem("Distrito");
    const ruta = form.elements.namedItem("Ruta");
    const estrategia = form.elements.namedItem("Estrategia");
    const camposEstrategia = form.querySelectorAll("[data-strategy-field]");
    const descripcionEstrategia = document.getElementById("hotspots-strategy-description");
    const url = form.dataset.geographyUrl;
    let request = null;
    let sequence = 0;
    let catalogoGeograficoCargado = false;

    const actualizarCamposEstrategia = () => {
        for (const campo of camposEstrategia) {
            const activo = campo.dataset.strategyField === estrategia.value;
            const entrada = campo.querySelector("input");
            campo.hidden = !activo;
            entrada.disabled = !activo;
            entrada.required = activo;
        }

        if (descripcionEstrategia) {
            descripcionEstrategia.textContent = estrategia.value === "Percentil"
                ? descripcionEstrategia.dataset.percentileDescription
                : descripcionEstrategia.dataset.thresholdDescription;
        }
    };

    const reemplazar = (select, placeholder, opciones, conservar = true) => {
        // El valor de data-current solo se aplica durante la carga inicial.
        // Después, un valor vacío significa que el usuario eligió "Todos".
        const valor = conservar ? select.value : "";
        select.replaceChildren(new Option(placeholder, ""));
        for (const opcion of opciones ?? []) select.add(new Option(opcion, opcion));
        select.value = opciones?.includes(valor) ? valor : "";
    };

    const cargar = async (origen) => {
        request?.abort();
        const actual = ++sequence;
        request = new AbortController();
        const parametros = new URLSearchParams();
        if (origen === "ruta") {
            if (ruta.value) parametros.set("ruta", ruta.value);
        } else {
            if (provincia.value) parametros.set("provincia", provincia.value);
            if (canton.value) parametros.set("canton", canton.value);
            if (distrito.value) parametros.set("distrito", distrito.value);
        }

        for (const combo of [provincia, canton, distrito, ruta]) combo.disabled = true;
        try {
            if (!catalogoGeograficoCargado) {
                const catalogoRespuesta = await fetch(url, {
                    signal: request.signal,
                    headers: { Accept: "application/json" }
                });
                if (!catalogoRespuesta.ok) throw new Error("No fue posible cargar las provincias.");
                const catalogo = await catalogoRespuesta.json();
                if (actual !== sequence) return;
                reemplazar(provincia, "Todas", catalogo.provincias);
                catalogoGeograficoCargado = true;
            }
            const respuesta = await fetch(`${url}?${parametros}`, {
                signal: request.signal,
                headers: { Accept: "application/json" }
            });
            if (!respuesta.ok) throw new Error("No fue posible cargar las ubicaciones.");
            const datos = await respuesta.json();
            if (actual !== sequence) return;

            if (origen === "ruta") {
                // No reemplazar el catálogo completo de provincias al consultar una ruta.
                // Si la ruta pertenece a una sola provincia, la seleccionamos automáticamente.
                if (datos.provincias?.length === 1 &&
                    Array.from(provincia.options).some(opcion => opcion.value === datos.provincias[0]))
                    provincia.value = datos.provincias[0];
                reemplazar(canton, "Todos", datos.cantones);
                reemplazar(distrito, "Todos", datos.distritos);
            } else {
                reemplazar(ruta, "Todas", datos.rutas);
                if (provincia.value) reemplazar(canton, "Todos", datos.cantones);
                else reemplazar(canton, "Todos", [], false);
                if (canton.value) reemplazar(distrito, "Todos", datos.distritos);
                else reemplazar(distrito, "Todos", [], false);
            }

            provincia.disabled = false;
            canton.disabled = !provincia.value;
            distrito.disabled = !canton.value;
            ruta.disabled = false;
        } catch (error) {
            if (error.name !== "AbortError" && actual === sequence)
                form.dataset.geographyError = error.message;
        }
    };

    provincia.addEventListener("change", () => {
        canton.value = "";
        distrito.value = "";
        cargar("ubicacion");
    });

    canton.addEventListener("change", () => {
        distrito.value = "";
        cargar("ubicacion");
    });

    distrito.addEventListener("change", () => cargar("ubicacion"));
    estrategia.addEventListener("change", actualizarCamposEstrategia);

    ruta.addEventListener("change", () => {
        if (!ruta.value) {
            cargar("ubicacion");
            return;
        }
        cargar("ruta");
    });

    form.addEventListener("submit", () => {
        // Los campos dependientes pueden estar deshabilitados visualmente, pero
        // sus valores seleccionados deben viajar al servidor al recalcular.
        for (const combo of [provincia, canton, distrito, ruta])
            combo.disabled = false;
        form.setAttribute("aria-busy", "true");
        if (carga) carga.hidden = false;
        document.body.classList.add("dashboard-is-loading");
    });

    for (const combo of [provincia, canton, distrito, ruta]) {
        const valor = combo.dataset.current;
        if (valor) combo.add(new Option(valor, valor));
        combo.value = valor || "";
    }
    actualizarCamposEstrategia();
    cargar(ruta.dataset.current ? "ruta" : "ubicacion");
})();
