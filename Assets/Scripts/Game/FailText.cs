namespace Assets.Scripts
{
    // 하려던 일이 안 된 까닭을 알리는 글. 무엇이 문제인지와 어떻게 하면 되는지를 한 줄로 적는다.
    public static class FailText
    {
        public static string Of(FailReason reason)
        {
            switch (reason)
            {
                case FailReason.NotWorking: return "근무가 시작되면 쓸 수 있어요";
                case FailReason.PrinterClerk: return "햄스터가 쓰는 중이에요. 때리면 비켜요";
                case FailReason.PrinterFriend: return "친구가 쓰는 중이에요";
                case FailReason.PrinterEmpty: return "종이가 떨어졌어요. 인쇄 종이를 넣어야 해요";
                case FailReason.SheetsLeft: return "종이가 남아 있어요. 다 쓴 뒤에 넣을 수 있어요";
                case FailReason.HandsFull: return "송장은 5장까지만 들 수 있어요";
                case FailReason.PileEmpty: return "다 떨어졌어요. 곧 다시 채워져요";
                case FailReason.RailBroken: return "검수기가 고장 났어요. 때려서 고쳐야 해요";
                case FailReason.RailNotGoods: return "레일에는 물건만 올릴 수 있어요";
                case FailReason.RailNotOrdered: return "지금 주문에 없는 물건이에요";
                case FailReason.RailEnough: return "이 물건은 필요한 만큼 이미 검수했어요";
                case FailReason.NoCarton: return "빈 박스가 없어요. 접힌 박스를 이 자리에 놓아야 해요";
                case FailReason.SlotFilled: return "이미 물건이 든 상자가 있어요";
                case FailReason.NotInspected: return "검수 레일을 먼저 지나야 해요";
                case FailReason.CartonTied: return "묶음째로는 못 올려요. 마우스 왼쪽을 눌러 풀어야 해요";
                case FailReason.CartonThere: return "이 자리에는 이미 박스가 있어요";
                case FailReason.AlreadyWrapped: return "뽁뽁이가 이미 들어 있어요";
                case FailReason.AlreadyLabeled: return "이미 송장을 붙인 상자예요";
                case FailReason.LabelNeedsGoods: return "물건이 든 상자에만 송장을 붙일 수 있어요";
                case FailReason.LabelNeedsTable: return "상자를 포장 테이블에 올려야 붙일 수 있어요";
                case FailReason.LabelBusy: return "다른 햄스터가 붙이는 중이에요";
                case FailReason.LabelTooFar: return "상자에서 너무 멀어졌어요";
                case FailReason.LabelRanOut: return "게이지가 다 떨어져서 송장을 놓쳤어요";
                case FailReason.PaperNoNumber: return "송장에 트럭 번호가 없어요. 쓰레기통에 버리고 다시 뽑으세요";
                case FailReason.PaperWrongNumber: return "송장에 없는 트럭 번호가 적혀 있어요. 다시 뽑으세요";
                case FailReason.PaperNoPicture: return "송장에 물건 그림이 없어요. 쓰레기통에 버리고 다시 뽑으세요";
                case FailReason.PaperWrongName: return "송장의 이름과 그림이 맞지 않아요. 오타를 확인하세요";
                case FailReason.PaperOtherGoods: return "상자에 든 물건과 송장이 달라요";
                case FailReason.PaperNoOrder: return "그 번호 트럭은 지금 이 물건이 필요 없어요";
                case FailReason.TruckNotBox: return "포장한 상자만 실을 수 있어요";
                case FailReason.TruckNoLabel: return "송장이 없는 상자예요. 먼저 송장을 붙이세요";
                case FailReason.TruckOtherNumber: return "트럭 번호가 달라요. 송장의 번호를 확인하세요";
                case FailReason.TruckNoOrder: return "이 트럭은 지금 이 상자가 필요 없어요. 다음 트럭을 기다려 보세요";
                case FailReason.TruckFull: return "그 자리에는 놓을 곳이 없어요";
                case FailReason.CannotThrow: return "이건 던질 수 없어요";
                case FailReason.CannotPocket: return "이건 주머니에 안 들어가요";
                case FailReason.PocketFull: return "주머니가 꽉 찼어요";
                case FailReason.LockerNeedsCrowbar: return "잠겨 있어요. 빠루가 있어야 열려요";
                case FailReason.VendorWaiting: return "아직 뽑을 수 없어요. 불이 켜지면 다시 누르세요";
                case FailReason.NoServing: return "지금은 배식을 안 해요";
                case FailReason.HasCigar: return "이미 담배를 물고 있어요";
                case FailReason.FeedNotWorking: return "근무가 시작되면 먹일 수 있어요";
                case FailReason.FeedIdler: return "일을 돕는 햄스터만 먹어요";
                case FailReason.FeedDazed: return "정신을 차린 뒤에 먹일 수 있어요";
                case FailReason.FeedFull: return "이번 근무에는 이미 먹었어요. 다른 햄스터에게 주세요";
                default: return null;
            }
        }
    }
}
