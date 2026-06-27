function incrementQuantity(rowIndex) {
    const input = document.getElementById(`quantite-${rowIndex}`);
    if (!input) return;
    const currentValue = parseInt(input.value) || 0;
    input.value = currentValue + 1;
    updateButtonStates();
}

function decrementQuantity(rowIndex) {
    const input = document.getElementById(`quantite-${rowIndex}`);
    if (!input) return;
    const currentValue = parseInt(input.value) || 0;
    
    // Si l'utilisateur est un employé (pas gérant/admin), vérifier qu'on ne diminue pas en dessous de la quantité initiale
    if (typeof window.isGerant !== 'undefined' && !window.isGerant) {
        const quantiteInitialeInput = document.getElementById(`quantite-initiale-${rowIndex}`);
        if (quantiteInitialeInput) {
            const quantiteInitiale = parseInt(quantiteInitialeInput.value) || 0;
            // Ne pas permettre de diminuer en dessous de la quantité initiale
            if (currentValue > quantiteInitiale) {
                input.value = currentValue - 1;
            }
        } else if (currentValue > 0) {
            // Si pas de quantité initiale, permettre la décrémentation normale
            input.value = currentValue - 1;
        }
    } else {
        // Gérant/Admin peuvent diminuer normalement
        if (currentValue > 0) {
            input.value = currentValue - 1;
        }
    }
    updateButtonStates();
}

function updateButtonStates() {
    document.querySelectorAll('[id^="btn-decrement-"]').forEach(button => {
        const rowIndex = button.id.replace('btn-decrement-', '');
        const input = document.getElementById(`quantite-${rowIndex}`);
        
        if (input) {
            // Lire la valeur de l'input
            let currentValue = parseInt(input.value);
            // Si la valeur est NaN, null ou undefined, traiter comme 0
            if (isNaN(currentValue)) {
                currentValue = 0;
            }
            
            // Si l'utilisateur est un employé (pas gérant/admin), vérifier la quantité initiale
            if (typeof window.isGerant !== 'undefined' && !window.isGerant) {
                const quantiteInitialeInput = document.getElementById(`quantite-initiale-${rowIndex}`);
                if (quantiteInitialeInput) {
                    const quantiteInitiale = parseInt(quantiteInitialeInput.value) || 0;
                    // Le bouton est désactivé si la valeur est <= 0 OU si elle est <= quantité initiale
                    button.disabled = currentValue <= 0 || currentValue <= quantiteInitiale;
                    if (currentValue <= quantiteInitiale && currentValue > 0) {
                        button.setAttribute('title', 'Vous ne pouvez pas diminuer la quantité initiale');
                    } else {
                        button.removeAttribute('title');
                    }
                } else {
                    // Si pas de quantité initiale, comportement normal
                    button.disabled = currentValue <= 0;
                    button.removeAttribute('title');
                }
            } else {
                // Gérant/Admin : le bouton est activé si la valeur > 0
                button.disabled = currentValue <= 0;
                button.removeAttribute('title');
            }
        }
    });
}

// Cache pour stocker les quantités par combinaison (foreignDataId + conditionId + estFoil)
const quantitesCache = new Map();

function getCacheKey(foreignDataId, conditionId, estFoil) {
    return `${foreignDataId}_${conditionId}_${estFoil}`;
}

function sauvegarderQuantite(row, foreignDataId, conditionId, estFoil) {
    const quantiteInput = row.querySelector('.quantite-input');
    const quantiteInitialeInput = row.querySelector('.quantite-initiale-input');
    if (quantiteInput && quantiteInitialeInput) {
        const quantite = parseInt(quantiteInput.value) || 0;
        const quantiteInitiale = parseInt(quantiteInitialeInput.value) || 0;
        const key = getCacheKey(foreignDataId, conditionId, estFoil);
        quantitesCache.set(key, {
            quantite: quantite,
            quantiteInitiale: quantiteInitiale,
            inventaireCarteId: parseInt(quantiteInput.getAttribute('data-inventaire-carte-id')) || null
        });
    }
}

function restaurerQuantite(row, foreignDataId, conditionId, estFoil) {
    const key = getCacheKey(foreignDataId, conditionId, estFoil);
    const cached = quantitesCache.get(key);
    if (cached) {
        const quantiteInput = row.querySelector('.quantite-input');
        const quantiteInitialeInput = row.querySelector('.quantite-initiale-input');
        const hiddenInventaireCarteId = row.querySelector('input[name*="InventaireCarteId"]');
        
        if (quantiteInput && quantiteInitialeInput) {
            quantiteInput.value = cached.quantite;
            quantiteInitialeInput.value = cached.quantiteInitiale;
            // Mettre à jour l'attribut data-quantite-initiale
            quantiteInput.setAttribute('data-quantite-initiale', cached.quantiteInitiale);
            
            if (cached.inventaireCarteId) {
                quantiteInput.setAttribute('data-inventaire-carte-id', cached.inventaireCarteId);
                quantiteInitialeInput.setAttribute('data-inventaire-carte-id', cached.inventaireCarteId);
                if (hiddenInventaireCarteId) {
                    hiddenInventaireCarteId.value = cached.inventaireCarteId;
                }
            }
            updateButtonStates();
        }
        return true;
    }
    return false;
}

// Gestion du changement de langue et condition - mise à jour automatique de la quantité
document.addEventListener('DOMContentLoaded', function() {
    // Appeler immédiatement
    updateButtonStates();
    
    // Attendre un peu pour s'assurer que tous les éléments sont chargés
    setTimeout(function() {
        updateButtonStates();
    }, 100);
    
    // Réessayer après un délai supplémentaire au cas où
    setTimeout(function() {
        updateButtonStates();
    }, 500);
    
    // Initialiser le cache avec les valeurs actuelles et s'assurer qu'un numéro est sélectionné
    document.querySelectorAll('tr').forEach(function(row) {
        const langueSelect = row.querySelector('.langue-select');
        const numeroSelect = row.querySelector('.numero-select');
        const conditionSelect = row.querySelector('.condition-select');
        const estFoilHidden = row.querySelector('input[name*="EstFoil"]');
        
        if (langueSelect && numeroSelect && conditionSelect) {
            const langueId = parseInt(langueSelect.value) || 0;
            const foreignDataId = parseInt(numeroSelect.value) || 0;
            const conditionId = parseInt(conditionSelect.value);
            const estFoil = estFoilHidden ? estFoilHidden.value === 'True' : false;
            
            // Si une langue est sélectionnée mais pas de numéro, sélectionner le premier numéro disponible
            if (langueId > 0 && foreignDataId === 0) {
                const premierNumeroDisponible = Array.from(numeroSelect.querySelectorAll('option'))
                    .find(opt => {
                        if (opt.value === '') return false;
                        const optLangueId = parseInt(opt.getAttribute('data-langue-id')) || 0;
                        return optLangueId === langueId;
                    });
                
                if (premierNumeroDisponible) {
                    numeroSelect.value = premierNumeroDisponible.value;
                    const newForeignDataId = parseInt(premierNumeroDisponible.value);
                    if (newForeignDataId > 0) {
                        sauvegarderQuantite(row, newForeignDataId, conditionId, estFoil);
                    }
                }
            } else if (foreignDataId > 0) {
                sauvegarderQuantite(row, foreignDataId, conditionId, estFoil);
            }
        }
    });
    
    // Écouteur pour le changement de langue - filtre les numéros disponibles
    document.querySelectorAll('.langue-select').forEach(function(select) {
        select.addEventListener('change', function() {
            const row = this.closest('tr');
            if (!row) return;

            const langueId = parseInt(this.value) || 0;
            const numeroSelect = row.querySelector('.numero-select');
            
            if (!numeroSelect) return;
            
            // Mettre à jour l'attribut data-langue-id
            numeroSelect.setAttribute('data-langue-id', langueId);
            
            // Filtrer les options du dropdown numéro selon la langue sélectionnée
            const options = numeroSelect.querySelectorAll('option');
            options.forEach(function(option) {
                if (option.value === '') {
                    // Garder l'option "Sélectionner un numéro"
                    option.style.display = '';
                } else {
                    const optionLangueId = parseInt(option.getAttribute('data-langue-id')) || 0;
                    if (langueId === 0 || optionLangueId === langueId) {
                        option.style.display = '';
                    } else {
                        option.style.display = 'none';
                    }
                }
            });
            
            // Si une langue est sélectionnée, sélectionner automatiquement le premier numéro disponible
            if (langueId > 0) {
                const selectedNumero = parseInt(numeroSelect.value) || 0;
                const selectedOption = numeroSelect.querySelector(`option[value="${selectedNumero}"]`);
                
                // Vérifier si le numéro actuel correspond à la nouvelle langue
                const numeroValidePourLangue = selectedNumero > 0 && selectedOption && 
                    parseInt(selectedOption.getAttribute('data-langue-id')) === langueId &&
                    selectedOption.style.display !== 'none';
                
                // Trouver le premier numéro disponible pour cette langue
                const premierNumeroDisponible = Array.from(numeroSelect.querySelectorAll('option'))
                    .find(opt => {
                        if (opt.value === '') return false;
                        const optLangueId = parseInt(opt.getAttribute('data-langue-id')) || 0;
                        return optLangueId === langueId && opt.style.display !== 'none';
                    });
                
                // Si le numéro actuel ne correspond pas à la nouvelle langue, sélectionner le premier disponible
                if (!numeroValidePourLangue && premierNumeroDisponible) {
                    numeroSelect.value = premierNumeroDisponible.value;
                    // Déclencher le changement de numéro pour mettre à jour la quantité
                    const changeEvent = new Event('change', { bubbles: true });
                    numeroSelect.dispatchEvent(changeEvent);
                } else if (!premierNumeroDisponible) {
                    // Si aucun numéro disponible, réinitialiser
                    numeroSelect.value = '';
                    const quantiteInput = row.querySelector('.quantite-input');
                    const quantiteInitialeInput = row.querySelector('.quantite-initiale-input');
                    if (quantiteInput && quantiteInitialeInput) {
                        quantiteInput.value = 0;
                        quantiteInitialeInput.value = 0;
                        quantiteInput.setAttribute('data-quantite-initiale', '0');
                    }
                    updateButtonStates();
                } else if (numeroValidePourLangue) {
                    // Si le numéro est déjà valide, s'assurer qu'il déclenche quand même la mise à jour
                    // (au cas où le changement de langue a été fait mais que le numéro n'a pas changé)
                    const changeEvent = new Event('change', { bubbles: true });
                    numeroSelect.dispatchEvent(changeEvent);
                }
            } else {
                // Si aucune langue n'est sélectionnée, réinitialiser le numéro et la quantité
                numeroSelect.value = '';
                const quantiteInput = row.querySelector('.quantite-input');
                const quantiteInitialeInput = row.querySelector('.quantite-initiale-input');
                if (quantiteInput && quantiteInitialeInput) {
                    quantiteInput.value = 0;
                    quantiteInitialeInput.value = 0;
                    quantiteInput.setAttribute('data-quantite-initiale', '0');
                }
                updateButtonStates();
            }
        });
    });
    
    // Écouteur pour le changement de numéro (ForeignData)
    document.querySelectorAll('.numero-select').forEach(function(select) {
        select.addEventListener('change', function() {
            const row = this.closest('tr');
            if (!row) return;

            const inventaireCarteId = parseInt(this.getAttribute('data-inventaire-carte-id')) || 0;
            const ancienForeignDataId = parseInt(this.getAttribute('data-initial-foreign-data-id')) || 0;
            const nouveauForeignDataId = parseInt(this.value) || 0;
            
            if (!nouveauForeignDataId) {
                // Si aucun numéro n'est sélectionné, réinitialiser
                const quantiteInput = row.querySelector('.quantite-input');
                const quantiteInitialeInput = row.querySelector('.quantite-initiale-input');
                if (quantiteInput && quantiteInitialeInput) {
                    quantiteInput.value = 0;
                    quantiteInitialeInput.value = 0;
                    quantiteInput.setAttribute('data-quantite-initiale', '0');
                }
                updateButtonStates();
                return;
            }
            
            const conditionSelect = row.querySelector('.condition-select');
            const conditionId = conditionSelect ? parseInt(conditionSelect.value) : null;
            const estFoilHidden = row.querySelector('input[name*="EstFoil"]');
            const estFoil = estFoilHidden ? estFoilHidden.value === 'True' : false;

            if (!conditionId) return;

            // Sauvegarder la quantité actuelle
            if (ancienForeignDataId > 0) {
                sauvegarderQuantite(row, ancienForeignDataId, conditionId, estFoil);
            }
            
            // Vérifier le cache
            if (restaurerQuantite(row, nouveauForeignDataId, conditionId, estFoil)) {
                const quantiteInput = row.querySelector('.quantite-input');
                const cachedInventaireCarteId = quantiteInput ? parseInt(quantiteInput.getAttribute('data-inventaire-carte-id')) || 0 : inventaireCarteId;
                this.setAttribute('data-inventaire-carte-id', cachedInventaireCarteId);
                this.setAttribute('data-initial-foreign-data-id', nouveauForeignDataId);
                return;
            }

            // Appeler l'API
            const quantiteInput = row.querySelector('.quantite-input');
            const quantiteInitialeInput = row.querySelector('.quantite-initiale-input');
            const hiddenInventaireCarteId = row.querySelector('input[name*="InventaireCarteId"]');
            
            // Mettre à jour EstFoil selon la ForeignData sélectionnée
            const selectedOption = this.options[this.selectedIndex];
            const aFoilDisponible = selectedOption.getAttribute('data-a-foil') === 'True';
            const aNonFoilDisponible = selectedOption.getAttribute('data-a-non-foil') === 'True';
            
            // Si la ForeignData ne supporte pas la finition actuelle, ajuster
            let nouvelEstFoil = estFoil;
            if (estFoil && !aFoilDisponible && aNonFoilDisponible) {
                nouvelEstFoil = false;
            } else if (!estFoil && !aNonFoilDisponible && aFoilDisponible) {
                nouvelEstFoil = true;
            }
            
            // Mettre à jour l'input hidden EstFoil si nécessaire
            if (nouvelEstFoil !== estFoil && estFoilHidden) {
                estFoilHidden.value = nouvelEstFoil;
            }
            
            fetch(`/Inventaire/GetQuantiteForLangue?inventaireCarteId=${inventaireCarteId}&foreignDataId=${nouveauForeignDataId}&estFoil=${nouvelEstFoil}`)
                .then(response => response.json())
                .then(data => {
                    if (data.success && quantiteInput && quantiteInitialeInput) {
                        quantiteInput.value = data.quantite;
                        quantiteInitialeInput.value = data.quantite;
                        // Mettre à jour l'attribut data-quantite-initiale
                        quantiteInput.setAttribute('data-quantite-initiale', data.quantite);

                        if (data.inventaireCarteId) {
                            quantiteInput.setAttribute('data-inventaire-carte-id', data.inventaireCarteId);
                            quantiteInitialeInput.setAttribute('data-inventaire-carte-id', data.inventaireCarteId);
                            this.setAttribute('data-inventaire-carte-id', data.inventaireCarteId);
                            if (hiddenInventaireCarteId) {
                                hiddenInventaireCarteId.value = data.inventaireCarteId;
                            }
                        }

                        this.setAttribute('data-initial-foreign-data-id', nouveauForeignDataId);
                        sauvegarderQuantite(row, nouveauForeignDataId, conditionId, nouvelEstFoil);
                        updateButtonStates();
                    }
                })
                .catch(error => {
                    console.error('Erreur lors de l\'appel API:', error);
                });
        });
    });

    // Écouteur pour le changement de condition
    document.querySelectorAll('.condition-select').forEach(function(select) {
        select.addEventListener('change', function() {
            const row = this.closest('tr');
            if (!row) return;

            const inventaireCarteId = parseInt(this.getAttribute('data-inventaire-carte-id')) || 0;
            const langueSelect = row.querySelector('.langue-select');
            const foreignDataId = langueSelect ? parseInt(langueSelect.value) : null;
            const ancienConditionId = parseInt(this.getAttribute('data-initial-condition-id'));
            const nouveauConditionId = parseInt(this.value);
            const estFoilHidden = row.querySelector('input[name*="EstFoil"]');
            const estFoil = estFoilHidden ? estFoilHidden.value === 'True' : false;

            if (!foreignDataId) return;

            // Sauvegarder la quantité actuelle
            sauvegarderQuantite(row, foreignDataId, ancienConditionId, estFoil);

            // Vérifier le cache
            if (restaurerQuantite(row, foreignDataId, nouveauConditionId, estFoil)) {
                this.setAttribute('data-initial-condition-id', nouveauConditionId.toString());
                return;
            }

            // Appeler l'API
            const quantiteInput = row.querySelector('.quantite-input');
            const quantiteInitialeInput = row.querySelector('.quantite-initiale-input');
            const hiddenInventaireCarteId = row.querySelector('input[name*="InventaireCarteId"]');
            
            fetch(`/Inventaire/GetQuantiteForCondition?inventaireCarteId=${inventaireCarteId}&foreignDataId=${foreignDataId}&conditionId=${nouveauConditionId}&estFoil=${estFoil}`)
                .then(response => response.json())
                .then(data => {
                    if (data.success && quantiteInput && quantiteInitialeInput) {
                        quantiteInput.value = data.quantite;
                        quantiteInitialeInput.value = data.quantite;
                        // Mettre à jour l'attribut data-quantite-initiale
                        quantiteInput.setAttribute('data-quantite-initiale', data.quantite);

                        if (data.inventaireCarteId) {
                            quantiteInput.setAttribute('data-inventaire-carte-id', data.inventaireCarteId);
                            quantiteInitialeInput.setAttribute('data-inventaire-carte-id', data.inventaireCarteId);
                            this.setAttribute('data-inventaire-carte-id', data.inventaireCarteId);
                            if (hiddenInventaireCarteId) {
                                hiddenInventaireCarteId.value = data.inventaireCarteId;
                            }
                        }

                        this.setAttribute('data-initial-condition-id', nouveauConditionId.toString());
                        sauvegarderQuantite(row, foreignDataId, nouveauConditionId, estFoil);
                        updateButtonStates();
                    }
                })
                .catch(error => {
                    console.error('Erreur lors de l\'appel API:', error);
                });
        });
    });
});

// Fonction pour gérer la saisie dans l'input de quantité
function handleQuantiteInput(input) {
    let value = parseInt(input.value) || 0;
    
    // Si l'utilisateur est un employé (pas gérant/admin), empêcher de saisir une valeur inférieure à la quantité initiale
    if (typeof window.isGerant !== 'undefined' && !window.isGerant) {
        // Récupérer la quantité initiale depuis l'input hidden
        const rowIndex = input.getAttribute('data-row-index');
        const quantiteInitialeInput = document.getElementById(`quantite-initiale-${rowIndex}`);
        if (quantiteInitialeInput) {
            const quantiteInitiale = parseInt(quantiteInitialeInput.value) || 0;
            // S'assurer que la valeur ne soit pas inférieure à la quantité initiale
            if (value < quantiteInitiale) {
                value = quantiteInitiale;
                input.value = value;
            }
        }
    }
    
    // Limiter la valeur maximale
    value = Math.max(0, Math.min(999999, value));
    input.value = value;
    updateButtonStates();
}

document.addEventListener('input', function(e) {
    if (e.target.type === 'number' && e.target.id.startsWith('quantite-')) {
        // La fonction handleQuantiteInput est déjà appelée via oninput
        updateButtonStates();
    }
});


