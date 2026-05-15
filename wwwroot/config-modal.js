document.addEventListener('keydown', (e) => {
    // Ctrl+Ñ abre el modal
    if (e.ctrlKey && e.key === 'ñ') {
        e.preventDefault();
        document.getElementById('configModal').classList.add('active');
    }
});

document.getElementById('configLoginBtn').addEventListener('click', async () => {
    const username = document.getElementById('configUsername').value;
    const password = document.getElementById('configPassword').value;

    const response = await fetch('/api/config/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ username, password })
    });

    if (response.ok) {
        const result = await response.json();
        // Mostrar formulario con config desencriptado
        populateConfigForm(result.data);
    } else {
        alert('Autenticación fallida');
    }
});

document.getElementById('configSaveBtn').addEventListener('click', async () => {
    const newConfig = getConfigFromForm();
    
    const response = await fetch('/api/config/update', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(newConfig)
    });

    if (response.ok) {
        alert('Configuración guardada');
        // Recargar aplicación o notificar cambios
        location.reload();
    }
});