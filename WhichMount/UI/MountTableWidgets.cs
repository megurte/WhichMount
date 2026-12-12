using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Common.Math;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using WhichMount.Models;
using WhichMount.Utils;

namespace WhichMount.UI;

public static class MountTableWidgets
{
    public const float IconSize = 64f;
    public const float RowHeight = 66f;

    public static Vector4 GetBooleanColor(bool condition)
    {
        return condition ? Constants.GreenTextColor : Constants.RedTextColor;
    }

    public static void DrawMountIcon(ITextureProvider textureProvider, uint iconId)
    {
        var icon = textureProvider.GetFromGameIcon(new GameIconLookup(iconId)).GetWrapOrEmpty();
        ImGui.Image(icon.Handle, new Vector2(IconSize, IconSize));
    }

    public static void AddIconColumn(ITextureProvider textureProvider, MountModel mount, MountChatLinks chatLinks)
    {
        ImGui.TableNextColumn();
        DrawMountIcon(textureProvider, mount.IconId);

        if (ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            ImGui.SetTooltip(chatLinks.IsNativeLink(mount)
                                 ? "Click to link this mount in chat"
                                 : "Click to link this mount in chat\n(clickable only for Plugins users)");
        }

        if (ImGui.IsItemClicked())
            chatLinks.ShareToChat(mount);
    }

    public static void AddTextColumn(string msg, bool centerAlign = false)
    {
        ImGui.TableNextColumn();
        if (centerAlign)
        {
            CenterInColumn(msg);
        }
        ImGui.TextUnformatted(msg);
    }

    public static void AddTextColumn(string msg, Vector4 color, bool centerAlign = false)
    {
        ImGui.TableNextColumn();
        if (centerAlign)
        {
            CenterInColumn(msg);
        }
        using (ImRaii.PushColor(ImGuiCol.Text, color))
            ImGui.TextUnformatted(msg);
    }

    public static void AddWrappedTextColumn(string msg)
    {
        ImGui.TableNextColumn();
        ImGui.TextWrapped(msg);
    }

    public const string ConvertedPriceLabel = "Converted price:";

    private const string ConvertedPriceTooltip =
        "This is an approximate price converted from USD.\n" +
        "The actual price may change depending on the current exchange rate.";

    public static void AddAcquiredByColumn(string acquiredBy, string? convertedPrice)
    {
        ImGui.TableNextColumn();
        ImGui.TextWrapped(acquiredBy);
        if (convertedPrice == null)
            return;

        ImGui.Dummy(new Vector2(0, ImGui.GetStyle().ItemSpacing.Y));
        using (ImRaii.Group())
        {
            ImGui.TextDisabled(ConvertedPriceLabel);
            ImGui.SameLine();
            ImGui.TextColored(Constants.ConvertedPriceColor, convertedPrice);
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(ConvertedPriceTooltip);
    }

    public static void AddUnlockStatusColumn(bool unlocked)
    {
        AddTextColumn(unlocked ? "Unlocked" : "Locked", GetBooleanColor(unlocked), true);
    }

    public static void AddCenteredHeader(string label)
    {
        ImGui.TableNextColumn();
        var cellWidth = ImGui.GetColumnWidth();
        var cursor = ImGui.GetCursorScreenPos();
        ImGui.TableHeader($"##{label}");
        var textSize = ImGui.CalcTextSize(label);
        var textPos = new Vector2(cursor.X + ((cellWidth - textSize.X) * 0.5f), cursor.Y);
        ImGui.GetWindowDrawList().AddText(textPos, ImGui.GetColorU32(ImGuiCol.Text), label);
    }

    private static void CenterInColumn(string text)
    {
        var cellWidth = ImGui.GetColumnWidth();
        var textSize = ImGui.CalcTextSize(text);
        var cursorPos = ImGui.GetCursorScreenPos();
        var offsetX = (cellWidth - textSize.X) * 0.5f;
        ImGui.SetCursorScreenPos(new Vector2(cursorPos.X + offsetX, cursorPos.Y));
    }
}
