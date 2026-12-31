namespace Assets.Scripts
{
    // 하려던 일이 안 된 까닭. 판이 정해서 그 사람에게만 알린다(SimEventType.ActionFailed). 보여 줄 글은 화면의 FailText에 있다.
    public enum FailReason
    {
        None,
        NotWorking,        // 근무 중이 아니다
        PrinterClerk, PrinterFriend, PrinterEmpty, SheetsLeft,
        HandsFull,         // 송장을 이미 5장 들었다
        PileEmpty,
        RailBroken, RailNotGoods, RailNotOrdered, RailEnough,
        NoCarton, SlotFilled, NotInspected, CartonTied, CartonThere, AlreadyWrapped, AlreadyLabeled,
        LabelNeedsGoods, LabelNeedsTable, LabelBusy, LabelTooFar, LabelRanOut,
        PaperNoNumber, PaperWrongNumber, PaperNoPicture, PaperWrongName, PaperOtherGoods, PaperNoOrder,
        TruckNotBox, TruckNoLabel, TruckOtherNumber, TruckNoOrder, TruckFull,
        CannotThrow, CannotPocket, PocketFull,
        LockerNeedsCrowbar, VendorWaiting, HasCigar, NoServing,
        FeedNotWorking, FeedIdler, FeedDazed, FeedFull,   // 해바라기씨를 안 먹는다(BarnSystem.Why)
    }
}
