import {api} from '../../api/apiClient.js';
import {showToast} from '../../toast/toastService.js';

export async function getAllPresets() {
    try {
        const response = await api.get('/api/presets/list');
        return response.data || [];
    } catch (error) {
        showToast('error', error.message || 'Failed to load presets');
        return [];
    }
}

export async function getPreset(name) {
    try {
        const response = await api.get(`/api/presets/get?name=${encodeURIComponent(name)}`);
        return response.data;
    } catch (error) {
        showToast('error', error.message || 'Failed to load preset');
        throw error;
    }
}

export async function savePreset(name) {
    try {
        const response = await api.post('/api/presets/save', { name });
        showToast('success', response.message || 'Preset saved');
        return true;
    } catch (error) {
        showToast('error', error.message || 'Failed to save preset');
        return false;
    }
}

export async function loadPreset(name) {
    try {
        const response = await api.post('/api/presets/load', { name });
        showToast('success', response.message || 'Preset loaded');
        return true;
    } catch (error) {
        showToast('error', error.message || 'Failed to load preset');
        return false;
    }
}

export async function deletePreset(name) {
    try {
        const response = await api.delete(`/api/presets/delete?name=${encodeURIComponent(name)}`);
        showToast('success', response.message || 'Preset deleted');
        return true;
    } catch (error) {
        showToast('error', error.message || 'Failed to delete preset');
        return false;
    }
}
