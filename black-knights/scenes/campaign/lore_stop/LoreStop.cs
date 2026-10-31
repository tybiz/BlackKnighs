using BlackKnights.Core.Content;
using BlackKnights.Game.Autoload;
using BlackKnights.Game.Presentation;
using BlackKnights.Game.Scenes.Ui;
using Godot;

namespace BlackKnights.Game.Scenes.Campaign;

/// <summary>
/// The current campaign level's lore pages, then its duel (layout in lore_stop.tscn). Pages without art keep
/// the placeholder image from the scene. Enter/Continue goes on, Esc/Back returns to the previous page or the menu.
/// </summary>
public partial class LoreStop : ColorRect
{
	CampaignLevelDefinition _level = null!;
	Texture2D _placeholder = null!;
	FancyButton _continue = null!;
	int _page;

	public override void _Ready()
	{
		if (App.Instance.CampaignLevel is not { } level)
		{
			App.Instance.GoTo(ScenePaths.MainMenu);
			return;
		}
		_level = level;
		_placeholder = GetNode<TextureRect>("%Image").Texture;
		_continue = GetNode<FancyButton>("%Continue");
		_continue.Pressed += Next;
		GetNode<Button>("%Back").Pressed += Previous;
		GetNode<Label>("%Chapter").Text = level.Chapter ?? "";
		ShowPage(0);
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (input.IsActionPressed("ui_accept")) Next();
		else if (input.IsActionPressed("ui_cancel")) Previous();
		else return;
		GetViewport().SetInputAsHandled();
	}

	void ShowPage(int page)
	{
		_page = page;
		var lore = _level.Lore;
		var current = page < lore.Count ? lore[page] : null;
		GetNode<Label>("%Title").Text = current?.Title ?? _level.Title;
		GetNode<Label>("%Text").Text = current?.Text ?? "";
		GetNode<TextureRect>("%Image").Texture =
			current?.Image is { } image ? Textures.Load(AssetPaths.CampaignImage(image)) ?? _placeholder : _placeholder;
		GetNode<Label>("%Page").Text = lore.Count > 1 ? $"{page + 1}/{lore.Count}" : "";
		_continue.Text = page >= lore.Count - 1 ? "Fight" : "Continue";
	}

	void Next()
	{
		if (_page < _level.Lore.Count - 1) ShowPage(_page + 1);
		else App.Instance.StartLocalMatch();
	}

	void Previous()
	{
		if (_page > 0) ShowPage(_page - 1);
		else App.Instance.GoTo(ScenePaths.MainMenu);
	}
}
