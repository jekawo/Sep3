using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Components.Pages;

public partial class EmergencyContact : ComponentBase
{
    public EmergencyContact(IEmergencyContactService emergencyContactService)
    {
        EmergencyContactService = emergencyContactService;
    }

    private readonly IEmergencyContactService EmergencyContactService;

    private EmergencyContactForm form = new();

    private List<EmergencyContactDto>? contacts;
    private string? loadError;

    private bool saving = false;
    private string? error;
    private string? saved;

    private EmergencyContactDto? editing;
    private EmergencyContactDto? contactToRemove;
    private InputText? nameInput;
    private bool focusName;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            contacts = await EmergencyContactService.GetMineAsync();
        }
        catch (Exception)
        {
            loadError = "We couldn't load your emergency contacts. Try again later.";
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (focusName && nameInput?.Element is { } element)
        {
            focusName = false;
            await element.FocusAsync();
        }
    }

    private void StartEdit(EmergencyContactDto contact)
    {
        editing = contact;
        form = new EmergencyContactForm
        {
            Name = contact.Name,
            Phone = contact.Phone,
            Relation = contact.Relation
        };
        error = null;
        saved = null;
        focusName = true;
    }

    private void CancelEdit()
    {
        editing = null;
        form = new EmergencyContactForm();
        error = null;
    }

    private Task SaveAsync() =>
        editing is null ? AddEmergencyContactAsync() : UpdateEmergencyContactAsync(editing);

    private async Task UpdateEmergencyContactAsync(EmergencyContactDto contact)
    {
        saving = true;
        error = null;
        saved = null;

        try
        {
            var updated = await EmergencyContactService.UpdateEmergencyContactAsync(contact.Phone,
                new UpdateEmergencyContactRequest
                {
                    Name = form.Name,
                    Phone = form.Phone,
                    Relation = form.Relation
                });

            if (contacts is not null && contacts.IndexOf(contact) is var index and >= 0)
                contacts[index] = updated;

            saved = $"{updated.Name} was updated.";
            editing = null;
            form = new EmergencyContactForm();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            error = "You already have a contact with this phone number.";
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            error = "This contact no longer exists.";
        }
        catch (Exception)
        {
            error = "We couldn't save your changes. Try again.";
        }
        finally
        {
            saving = false;
        }
    }

    private async Task RemoveAsync()
    {
        if (contactToRemove is not { } contact)
            return;

        contactToRemove = null;
        error = null;
        saved = null;

        try
        {
            await EmergencyContactService.DeleteEmergencyContactAsync(contact.Phone);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            // Already gone, so the list should drop it as well.
        }
        catch (Exception)
        {
            error = $"We couldn't remove {contact.Name}. Try again.";
            return;
        }

        contacts?.Remove(contact);

        if (editing == contact)
            CancelEdit();

        saved = $"{contact.Name} was removed.";
    }

    private async Task AddEmergencyContactAsync()
    {
        saving = true;
        error = null;
        saved = null;

        try
        {
            var added = await EmergencyContactService.AddEmergencyContactAsync(new AddEmergencyContactRequest
            {
                Name = form.Name,
                Phone = form.Phone,
                Relation = form.Relation
            });

            contacts?.Add(added);
            saved = $"{form.Name} was added as your emergency contact. You can add another.";
            form = new EmergencyContactForm();
        }
        catch (Exception)
        {
            error = "We couldn't save your emergency contact. Try again.";
        }
        finally
        {
            saving = false;
        }
    }

    // The rules match the API: name 1-100 characters, phone 8-15 digits (spaces and a leading + are fine),
    // relation at most 50 characters. The API checks them again, so this only gives faster feedback.
    private class EmergencyContactForm
    {
        [Required(ErrorMessage = "Enter a name.")]
        [StringLength(100, ErrorMessage = "The name can be at most 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a phone number.")]
        [RegularExpression(@"^\s*\+?(\s*\d){8,15}\s*$",
            ErrorMessage = "The phone number must have 8-15 digits.")]
        public string Phone { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "The relation can be at most 50 characters.")]
        public string? Relation { get; set; }
    }
}
