import {createElement, getElem, on} from '../../utils/dom.js';
import {getAllPresets, savePreset, loadPreset, deletePreset} from '../../hooks/actions/presetHook.js';
import {openConfirmModal} from '../ui/confirmModal.js';

let presetsCache = [];

export async function setupPresetManager() {
    const card = document.querySelector('.preset-manager-card');
    if (!card) {
        console.error('PresetManager: preset-manager-card not found');
        return;
    }

    card.innerHTML = '';
    const wrapper = createElement('div', {class: 'preset-module'});

    wrapper.innerHTML = `
        <div class="preset-header">
            <div class="preset-title-group">
                <h3>Loadout Presets</h3>
                <div class="info-tooltip"
                     data-tooltip="Save and load weapon/tome loadouts. Compatible with LoadoutPresets mod.">
                    ?
                </div>
            </div>
            <div class="preset-controls">
                <button class="quick-action-button" id="save-preset-btn" type="button">
                    💾 Save Current
                </button>
            </div>
        </div>
        <div class="preset-list-container">
            <div id="preset-list" class="preset-list"></div>
        </div>
    `;

    card.appendChild(wrapper);

    const saveBtn = getElem('save-preset-btn');
    const presetList = getElem('preset-list');

    if (!saveBtn || !presetList) {
        console.error('PresetManager: Missing DOM elements');
        return;
    }

    on(saveBtn, 'click', handleSavePreset);

    await refreshPresetList();
}

async function refreshPresetList() {
    const presetList = getElem('preset-list');
    if (!presetList) return;

    presetsCache = await getAllPresets();

    if (presetsCache.length === 0) {
        presetList.innerHTML = '<div class="preset-empty">No presets saved yet</div>';
        return;
    }

    presetList.innerHTML = '';

    presetsCache.forEach(preset => {
        const item = createElement('div', {class: 'preset-item'});

        const lastModified = new Date(preset.lastModified).toLocaleDateString();

        item.innerHTML = `
            <div class="preset-info">
                <div class="preset-name">${escapeHtml(preset.name)}</div>
                <div class="preset-details">
                    ${preset.weaponCount} weapons, ${preset.tomeCount} tomes • ${lastModified}
                </div>
            </div>
            <div class="preset-actions">
                <button class="preset-btn preset-load-btn" data-name="${escapeHtml(preset.name)}" title="Load this preset">
                    📂 Load
                </button>
                <button class="preset-btn preset-delete-btn" data-name="${escapeHtml(preset.name)}" title="Delete this preset">
                    🗑️
                </button>
            </div>
        `;

        presetList.appendChild(item);
    });

    // Attach event listeners
    presetList.querySelectorAll('.preset-load-btn').forEach(btn => {
        on(btn, 'click', () => handleLoadPreset(btn.dataset.name));
    });

    presetList.querySelectorAll('.preset-delete-btn').forEach(btn => {
        on(btn, 'click', () => handleDeletePreset(btn.dataset.name));
    });
}

async function handleSavePreset() {
    const presetName = prompt('Enter a name for this preset:');
    
    if (!presetName || presetName.trim() === '') {
        return;
    }

    const trimmedName = presetName.trim();

    // Check if preset already exists
    const exists = presetsCache.some(p => p.name.toLowerCase() === trimmedName.toLowerCase());
    
    if (exists) {
        const result = await openConfirmModal({
            title: 'Overwrite Preset?',
            message: `A preset named "${escapeHtml(trimmedName)}" already exists. Do you want to overwrite it?`,
            buttons: [
                {id: 'cancel', label: 'Cancel', variant: 'default'},
                {id: 'overwrite', label: 'Overwrite', variant: 'primary'}
            ]
        });

        if (result !== 'overwrite') {
            return;
        }
    }

    const success = await savePreset(trimmedName);
    if (success) {
        await refreshPresetList();
    }
}

async function handleLoadPreset(name) {
    const result = await openConfirmModal({
        title: 'Load Preset',
        message: `Load preset "${escapeHtml(name)}"? This will replace your current loadout.`,
        buttons: [
            {id: 'cancel', label: 'Cancel', variant: 'default'},
            {id: 'load', label: 'Load', variant: 'primary'}
        ]
    });

    if (result === 'load') {
        const success = await loadPreset(name);
        if (success) {
            // Refresh weapon inventory display
            const weaponActions = await import('../inventory/weaponActions.js');
            if (weaponActions.applyWeaponInventory) {
                const {getWeaponInventory} = await import('../../hooks/actions/weaponDataHook.js');
                const {getTomeInventory} = await import('../../hooks/actions/tomeDataHook.js');
                
                const [weaponInv, tomeInv] = await Promise.all([
                    getWeaponInventory(),
                    getTomeInventory()
                ]);
                
                weaponActions.applyWeaponInventory(weaponInv);
                weaponActions.applyTomeInventory(tomeInv);
            }
        }
    }
}

async function handleDeletePreset(name) {
    const result = await openConfirmModal({
        title: 'Delete Preset',
        message: `Are you sure you want to delete "${escapeHtml(name)}"?`,
        buttons: [
            {id: 'cancel', label: 'Cancel', variant: 'default'},
            {id: 'delete', label: 'Delete', variant: 'primary'}
        ]
    });

    if (result === 'delete') {
        const success = await deletePreset(name);
        if (success) {
            await refreshPresetList();
        }
    }
}

function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}
