public class PlayerViewDraggable : DraggableUIElement<PlayerViewDraggable, PlayerSlot>
{
    public PlayerView PlayerView;

    public void RevertPosition()
    {
        if (PlayerView.AttachedSlot == null)
            return;

        PlayerView.AttachedSlot.AttachPlayerView(PlayerView);

        return;
    }

}