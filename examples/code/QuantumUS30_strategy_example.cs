// ─────────────────────────────────────────────────────────────────────────────
// Quantum US30 Pepper — Example Strategy Skeleton (cTrader / cAlgo C#)
// Upload this file to the journal to unlock the Strategy Intelligence panel.
// ─────────────────────────────────────────────────────────────────────────────
using System;
using cAlgo.API;
using cAlgo.API.Indicators;

namespace cAlgo.Robots
{
    [Robot(TimeZone = TimeZones.EasternStandardTime, AccessRights = AccessRights.None)]
    public class Quantum_us30pepper : Robot
    {
        // ── Risk & Sizing ────────────────────────────────────────────────────
        [Parameter("Risk % per trade", DefaultValue = 1.2, MinValue = 0.1, MaxValue = 5)]
        public double RiskPercent { get; set; }

        [Parameter("Max Lot Size", DefaultValue = 1.0, MinValue = 0.01)]
        public double MaxLotSize { get; set; }

        // ── SL / TP ──────────────────────────────────────────────────────────
        [Parameter("Stop Loss (pts)", DefaultValue = 61.5, MinValue = 10)]
        public double SlPts { get; set; }

        [Parameter("Take Profit (pts)", DefaultValue = 122.5, MinValue = 10)]
        public double TpPts { get; set; }

        // ── Spread & Slippage ────────────────────────────────────────────────
        [Parameter("Max Spread (pts)", DefaultValue = 5, MinValue = 1)]
        public double MaxSpread { get; set; }

        [Parameter("Max Slippage (pts)", DefaultValue = 15, MinValue = 0)]
        public double MaxSlippage { get; set; }

        // ── Session ──────────────────────────────────────────────────────────
        [Parameter("Session Start Hour (NY)", DefaultValue = 9)]
        public int SessionStartHour { get; set; }

        [Parameter("Session End Hour (NY)",   DefaultValue = 15)]
        public int SessionEndHour { get; set; }

        [Parameter("Force Close Hour (NY)",   DefaultValue = 16)]
        public int ForceCloseHour { get; set; }

        // ── News Filter ───────────────────────────────────────────────────────
        [Parameter("News Pause Minutes Before", DefaultValue = 30)]
        public int NewsPauseBefore { get; set; }

        [Parameter("News Pause Minutes After",  DefaultValue = 30)]
        public int NewsPauseAfter { get; set; }

        // ── Internal state ───────────────────────────────────────────────────
        private MovingAverage _fastMa;
        private MovingAverage _slowMa;

        protected override void OnStart()
        {
            Print("✅ Quantum US30 Pepper started.");
            Print($"✅ RiskPercent={RiskPercent} | SL={SlPts} | TP={TpPts}");
            Print($"✅ MaxSpread={MaxSpread} | MaxSlippage={MaxSlippage}");
            Print($"✅ Session NY: {SessionStartHour}h–{SessionEndHour}h | ForceClose={ForceCloseHour}h");

            _fastMa = Indicators.MovingAverage(Bars.ClosePrices, 9,  MovingAverageType.Exponential);
            _slowMa = Indicators.MovingAverage(Bars.ClosePrices, 21, MovingAverageType.Exponential);

            // Log CSV headers for the journal
            Print("[OPEN_CSV]  event,tradingDay,label,tradeType,posId,...");
            Print("[CLOSE_CSV] event,tradingDay,label,tradeType,posId,closeReason,...,netProfit");
            Print("[DAY_SUMMARY] event,tradingDay,openCount,closeCount,netProfit,...");
        }

        protected override void OnBar()
        {
            var nyTime  = Server.Time.AddHours(-5); // Simplified offset
            var spread  = Symbol.Spread / Symbol.PipSize;

            // ── Session filter ────────────────────────────────────────────────
            if (nyTime.Hour < SessionStartHour || nyTime.Hour >= SessionEndHour) return;

            // ── Spread filter ─────────────────────────────────────────────────
            if (spread > MaxSpread)
            {
                Print($"⚠️ Spread too high: {spread:F1} pts");
                return;
            }

            // ── News filter (placeholder) ─────────────────────────────────────
            // if (IsNewsTime(nyTime)) return;

            // ── Signal: fast MA crosses slow MA ───────────────────────────────
            bool bullish = _fastMa.Result.Last(1) > _slowMa.Result.Last(1) &&
                           _fastMa.Result.Last(2) <= _slowMa.Result.Last(2);
            bool bearish = _fastMa.Result.Last(1) < _slowMa.Result.Last(1) &&
                           _fastMa.Result.Last(2) >= _slowMa.Result.Last(2);

            if (bullish) ExecuteTrade(TradeType.Buy);
            if (bearish) ExecuteTrade(TradeType.Sell);
        }

        private void ExecuteTrade(TradeType direction)
        {
            double lots = CalculateLots();
            if (lots <= 0) return;

            var result = ExecuteMarketOrder(direction, SymbolName, lots,
                                            label: "LONDON_1B1S",
                                            stopLossPips:  SlPts,
                                            takeProfitPips: TpPts,
                                            comment: "Quantum");

            if (result.IsSuccessful)
            {
                // Emit structured log line for the journal
                Print($"[OPEN_CSV] trade_open,{Server.Time:yyyy-MM-dd},LONDON_1B1S," +
                      $"{direction},{result.Position.Id},...,{SlPts},{TpPts}");
            }
        }

        private double CalculateLots()
        {
            double risk   = Account.Balance * (RiskPercent / 100.0);
            double slMoney = SlPts * Symbol.PipValue;
            if (slMoney <= 0) return 0;
            double rawLots = risk / slMoney;
            return Math.Min(Math.Round(rawLots, 2), MaxLotSize);
        }

        protected override void OnStop()
        {
            // Emit day summary for the journal
            Print("[DAY_SUMMARY] day_summary,...");
        }
    }
}
