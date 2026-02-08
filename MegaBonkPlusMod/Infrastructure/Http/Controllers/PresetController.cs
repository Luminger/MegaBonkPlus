using System;
using System.Collections.Generic;
using System.Text.Json;
using MegaBonkPlusMod.Core;
using MegaBonkPlusMod.Infrastructure.Http.Attributes;
using MegaBonkPlusMod.Models;
using MegaBonkPlusMod.Utils;

namespace MegaBonkPlusMod.Infrastructure.Http.Controllers
{
    [ApiController("/api/presets")]
    public class PresetController : ApiControllerBase
    {
        [HttpGet("/list")]
        public ApiResponse<List<PresetListItemViewModel>> GetAllPresets()
        {
            try
            {
                var presets = PresetManager.GetAllPresets();
                return Ok(presets, $"Retrieved {presets.Count} presets");
            }
            catch (Exception ex)
            {
                return ServerError<List<PresetListItemViewModel>>(ex.Message);
            }
        }

        [HttpGet("/get")]
        public ApiResponse<PresetDataViewModel> GetPreset(string name)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                    return BadRequest<PresetDataViewModel>("Preset name is required");

                var preset = PresetManager.LoadPreset(name);
                return Ok(preset, $"Loaded preset '{name}'");
            }
            catch (Exception ex)
            {
                return ServerError<PresetDataViewModel>(ex.Message);
            }
        }

        [HttpPost("/save")]
        public ApiResponse SavePreset(JsonElement payload)
        {
            try
            {
                if (!payload.TryGetProperty("name", out var nameElement))
                    return BadRequest("Preset name is required");

                var presetName = nameElement.GetString();
                if (string.IsNullOrWhiteSpace(presetName))
                    return BadRequest("Preset name cannot be empty");

                var preset = PresetManager.CaptureCurrentLoadout();
                
                MainThreadActionQueue.QueueAction(() =>
                {
                    PresetManager.SavePreset(presetName, preset);
                });

                return Ok($"Preset '{presetName}' saved successfully");
            }
            catch (Exception ex)
            {
                return ServerError(ex.Message);
            }
        }

        [HttpPost("/load")]
        public ApiResponse LoadPreset(JsonElement payload)
        {
            try
            {
                if (!payload.TryGetProperty("name", out var nameElement))
                    return BadRequest("Preset name is required");

                var presetName = nameElement.GetString();
                if (string.IsNullOrWhiteSpace(presetName))
                    return BadRequest("Preset name cannot be empty");

                var preset = PresetManager.LoadPreset(presetName);

                MainThreadActionQueue.QueueAction(() =>
                {
                    PresetManager.ApplyPreset(preset);
                });

                return Ok($"Preset '{presetName}' loaded successfully");
            }
            catch (Exception ex)
            {
                return ServerError(ex.Message);
            }
        }

        [HttpDelete("/delete")]
        public ApiResponse DeletePreset(string name)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                    return BadRequest("Preset name is required");

                PresetManager.DeletePreset(name);
                return Ok($"Preset '{name}' deleted successfully");
            }
            catch (Exception ex)
            {
                return ServerError(ex.Message);
            }
        }
    }
}
