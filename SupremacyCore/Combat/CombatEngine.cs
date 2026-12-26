// File:CombatEngine.cs
//
// Copyright (c) 2007 Mike Strobel
//
// This source code is subject to the terms of the Microsoft Reciprocal License (Ms-RL).
// For details, see <http://www.opensource.org/licenses/ms-rl.html>.
//
// All other rights reserved.

using Supremacy.Collections;
using Supremacy.Diplomacy;
using Supremacy.Entities;
using Supremacy.Game;
using Supremacy.Orbitals;
using Supremacy.Universe;
using Supremacy.Utility;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
//using System.Windows;

namespace Supremacy.Combat
{
    public delegate void NotifyCombatEndedCallback(CombatEngine engine);
    public delegate void SendCombatUpdateCallback(CombatEngine engine, CombatUpdate update);


    public abstract class CombatEngine
    {
        public readonly object SyncLock;
        public readonly object SyncLockTargetOnes;
        public readonly object SyncLockTargetTwos;
        protected const double BaseChanceToRetreat = 0.50;
        protected const double BaseChanceToAssimilate = 0.05;
        protected const double BaseChanceToRushFormation = 0.50;
        protected readonly Dictionary<ExperienceRank, double> _experienceAccuracy;
        protected readonly List<Tuple<CombatUnit, CombatWeapon[]>> _combatShips; // ships and stations
        private readonly string _sectorString;
        protected List<Tuple<CombatUnit, CombatWeapon[]>> _combatShipsTemp; // Update xyz declare temp array done
        protected Tuple<CombatUnit, CombatWeapon[]> _combatStation;
        protected readonly Dictionary<int, Civilization> _targetOneData;
        protected int _roundNumber;
        private bool _combatEngine_ready;
        private bool _running;
        private bool _bool_running_target_1;
        private bool _bool_running_target_2;

        private readonly bool _allSidesStandDown;

        protected readonly List<CombatAssets> _assets;
        private readonly SendCombatUpdateCallback _updateCallback;
        private readonly NotifyCombatEndedCallback _combatEndedCallback;
        private readonly Dictionary<int, CombatOrders> _orders; // locked to evaluate one civ at a time for combat order, key is OwnerID int
        private readonly Dictionary<int, CombatTargetPrimaries> _target_1_by_civ; // like orders
        private readonly Dictionary<int, CombatTargetSecondaries> _target_2_by_civ;
        protected Dictionary<int, int> _empireStrengths; // civID and int is total fire power of civ
        protected Dictionary<int, int> _civDurabilities; // cidID and int is total fire power of civ

        //private readonly Supremacy.Client.IClientContext.IAppContext _appContext;
        //private readonly IAppContext _appContext;

        [NonSerialized]
        //private string _text;
        private string _combatEngine_full_Report;
        //private IAppContext _appContext;

        //private bool _combatWriteDirectly;
        //private readonly string _destroyedString = "";
        //private readonly string _escapedString = "";
        //private readonly string _combatString = "";
        //private readonly string _nonCombatString = "";
        //private readonly string _newline = Environment.NewLine;

        //private readonly List<Civilization> _friendlyCivs = new List<Civilization> { };
        //private readonly List<Civilization> _otherCivs = new List<Civilization> { };

        //public bool BattelInOwnTerritory { get; set; }

        public int TotalFirepower { get; set; }

        //protected List<Civilization> FriendlyCivs => _friendlyCivs; // test 
        //protected List<Civilization> OtherCivs => _otherCivs;  // test 

        protected int CombatID { get; }

        protected bool Running
        {
            get
            {
                lock (SyncLock)
                {
                    return _running;
                }
            }
            private set
            {
                lock (SyncLock)
                {
                    _running = _combatEngine_ready; // just a dummy - please do not delete

                    _running = value;
                    if (_running)
                    {
                        _combatEngine_ready = false;
                    }
                }
            }
        }

        protected bool RunningTargetOne
        {
            get
            {
                lock (SyncLockTargetOnes)
                {
                    return _bool_running_target_1;
                }
            }
            private set
            {
                lock (SyncLockTargetOnes)
                {
                    _bool_running_target_1 = value;
                    if (_bool_running_target_1)
                    {
                        _combatEngine_ready = false;
                    }
                }
            }
        }

        protected bool RunningTargetTwo
        {
            get
            {
                lock (SyncLockTargetTwos)
                {
                    return _bool_running_target_2;
                }
            }
            private set
            {
                lock (SyncLockTargetTwos)
                {
                    _bool_running_target_2 = value;
                    if (_bool_running_target_2)
                    {
                        _combatEngine_ready = false;
                    }
                }
            }
        }

        public bool IsCombatOver
        {
            get
            {
                string _newline = Environment.NewLine;
                if (_roundNumber > 1)
                {
                    //_text = _combat_Automated_full_Report += _newline + _text;

                    // much too often
                    //Console.WriteLine(_newline + "Step_3667:; _combatEngine_full_Report > " /*+ _newline */
                    //        + _combatEngine_full_Report + " > end of _combatEngine_full_Report"
                    //        + _newline + _newline
                    //        + "Step_3668:;  > _combat_Automated_full_Report"
                    //        + Combat_Automated_full_Report + "............. > end of _combat_Automated_full_Report"
                    //        + _newline
                    //        );

                    return true;
                }

                //GameLog.Core.Combat.DebugFormat("_roundNumber = {0}", _roundNumber);
                //GameLog.Core.Combat.DebugFormat("_allSidesStandDown ={0}, IsCombatOver ={1} as HasSurvivingAssets ", _allSidesStandDown, (_assets.Count(assets => assets.HasSurvivingAssets) <= 1));
                if (_allSidesStandDown)
                {
                    Console.WriteLine(_newline + "Step_3665:; _combatEngine_full_Report" + _newline
                            + _combatEngine_full_Report + " > end of _combatEngine_full_Report");

                    return true;
                }

                if (_roundNumber > 1)
                {
                    //_text = _combat_Automated_full_Report += _newline + _text;
                    Console.WriteLine(_newline + "Step_3667:; _combatEngine_full_Report > " /*+ _newline */
                            + _combatEngine_full_Report + " > end of _combatEngine_full_Report"
                            + _newline + _newline
                            + "Step_3668:;  > _combat_Automated_full_Report"
                            + Combat_Automated_full_Report + "............. > end of _combat_Automated_full_Report"
                            + _newline
                            );

                    return true;
                }

                return false;  // before false

                //    int counter = 0;
                //TryAgain:

                //    try
                //    {
                //        return _assets.Count(assets => assets.HasSurvivingAssets) <= 1; //count assets less than or equal one for true/false
                //    }
                //    catch (Exception e)
                //    {
                //        _text = "Step_3398:; We changed _assets while counting, error message " + e;
                //        Console.WriteLine(_text);
                //        //_combat_Automated_full_Report += _newline + _text;
                //        GameLog.Core.Combat.WarnFormat(_text);
                //        System.Threading.Thread.Sleep(1000); // wait for a second
                //        if (counter > 2)
                //        {
                //            return true;
                //        }

                //        counter++;
                //        goto TryAgain;
                //        //throw;
                //    }

                //    //how ever:
                //    //return true;
                //    return false;

            } // end of get{}

        }

        public bool CombatEngine_Ready
        {
            get
            {
                lock (SyncLock)
                {
                    string _text = "Step_1398:; " + DateTime.Now + " > CombatEngine_Ready ??";
                    Console.WriteLine(_text);
                    if (Running || IsCombatOver || RunningTargetOne || RunningTargetTwo)
                    {
                        _text = "Step_1399:; > CombatEngine_Ready ?? > NO !!";
                        Console.WriteLine(_text);
                        return false;
                    }

                    return true;
                    //return _combatEngine_ready;
                }
            }
        }

        protected CombatEngine(
            List<CombatAssets> assets,
            SendCombatUpdateCallback updateCallback,
            NotifyCombatEndedCallback combatEndedCallback,
            string combReport = null)
        {
            bool _combatWriteDirectly = true;
            string _newline = Environment.NewLine;

            string _text = /*_newline + */"Step_3012:; CombatEngine.cs > protected CombatEngine...";
            //if (_combatWriteDirectly) 
            //Console.WriteLine(_text);
            //_combatEngine_full_Report += _newline + _text;

            _running = false;
            _bool_running_target_1 = false;
            _bool_running_target_2 = false;
            _allSidesStandDown = false;
            //_text += " "; // just placeholder to avoid a "is never used"
            string _combatString = " "; // just placeholder to avoid a "is never used"
            string _destroyedString = " "; // just placeholder to avoid a "is never used"
            string _escapedString = " "; // just placeholder to avoid a "is never used"
            string _nonCombatString = " "; // just placeholder to avoid a "is never used"
            _text += _newline + _destroyedString + _escapedString + _combatString + _nonCombatString;  // dummy
            //string _text = " "; // just placeholder to avoid a "is never used"
            CombatID = GameContext.Current.GenerateID();
            _roundNumber = 1;
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _updateCallback = updateCallback ?? throw new ArgumentNullException(nameof(updateCallback));
            _combatEndedCallback = combatEndedCallback ?? throw new ArgumentNullException(nameof(combatEndedCallback));
            _orders = new Dictionary<int, CombatOrders>();
            // in CombatOrders class there is the orders dictionary of int object orbital id and value enum combat order. Here int is OwnerID

            _empireStrengths = new Dictionary<int, int>();
            _civDurabilities = new Dictionary<int, int>();
            _target_1_by_civ = new Dictionary<int, CombatTargetPrimaries>();
            _target_2_by_civ = new Dictionary<int, CombatTargetSecondaries>();
            SyncLock = _orders;
            SyncLockTargetOnes = _target_1_by_civ;
            SyncLockTargetTwos = _target_2_by_civ;
            _combatShips = new List<Tuple<CombatUnit, CombatWeapon[]>>();


            _sectorString = GameEngine.LocationString(_assets[0].Location.ToString())/* + " > "*/;

            _text = "Step_3017:; " + _sectorString + " > cEngine > _combatId = " + CombatID + ", _roundNumber = " + _roundNumber
                + ", _target_1_by_civ= count= " + _target_1_by_civ.Count
                + ", _target_2_by_civ= count= " + _target_2_by_civ.Count
                ;

            //if (_combatWriteDirectly) 
            Console.WriteLine(_text);
            _combatEngine_full_Report += _newline + _text;
            //GameLog.Core.CombatDetails.DebugFormat(_text);

            foreach (CombatAssets _civAssets in _assets.ToList())
            {
                if (_civAssets.Station?.Source != null) // new build stations have no source
                {
                    _combatStation = new Tuple<CombatUnit, CombatWeapon[]>(
                        _civAssets.Station,
                        CombatWeapon.CreateWeapons(_civAssets.Station.Source));
                }

                foreach (CombatUnit shipStats in _civAssets.Ships_Combat.ToList())
                {
                    _combatShips.Add(new Tuple<CombatUnit, CombatWeapon[]>(
                        shipStats,
                        CombatWeapon.CreateWeapons(shipStats.Source)));
                }
                foreach (CombatUnit shipStats in _civAssets.Ships_NonCombat.ToList())
                {
                    _combatShips.Add(new Tuple<CombatUnit, CombatWeapon[]>(
                        shipStats,
                        CombatWeapon.CreateWeapons(shipStats.Source)));
                }
            }

            //Combat_Automated_full_Report = combReport;
        }

        public void SubmitOrders(CombatOrders orders)
        {
            string _text = "";
            //Lock is the keyword in C# that will ensure one thread is executing a piece of code at one time.
            lock (SyncLock)

            {
                this._orders[888] = orders;
                //orders[999] = orders;
                this._orders[777] = orders;
                if (!this._orders.ContainsKey(orders.OwnerID))
                {
                    this._orders[orders.OwnerID] = orders;
                    //var _list = orders[orders.OwnerID].

                    // doesn't work
                    //_text = "Step_3078:; adding orders in dictionary for civ.ID= " + orders.OwnerID + " > "; // + orders.targe ToString();
                    //// not available or: _orders_orders[orders.OwnerID].Values.orders.Value = Retreat
                    //Console.WriteLine(_text);
                    //_combatEngine_full_Report += _newline + _text;
                    //GameLog.Core.CombatDetails.DebugFormat(_text);
                }

                List<int> _outstandingOrders = _assets.Select(assets => assets.OwnerID).ToList(); // list of OwnerIDs, ints
                List<int> _dummyIDs = new List<int>
                {
                    777
                    , 888
                    //, 999
                };
                _outstandingOrders.AddRange(_dummyIDs);

                lock (this._orders)
                {
                    foreach (int civKey in this._orders.Keys)
                    {
                        _ = _outstandingOrders.Remove(civKey);
                    }

                    if (_outstandingOrders.Count == 0)
                    {
                        _combatEngine_ready = true;
                    }
                }
            }
        }

        public void SubmitTargetOnes(CombatTargetPrimaries targets)
        {
            lock (SyncLockTargetOnes) //Lock is the keyword in C# that will ensure one thread is executing a piece of code at one time.
            {
                if (!_target_1_by_civ.ContainsKey(targets.OwnerID))
                {
                    _target_1_by_civ[targets.OwnerID] = targets;
                }

                List<int> outstandingTargets = _assets.Select(assets => assets.OwnerID).ToList();

                lock (_target_1_by_civ)
                {
                    foreach (int civKey in _target_1_by_civ.Keys)
                    {
                        _ = outstandingTargets.Remove(civKey);
                    }

                    if (outstandingTargets.Count == 0)
                    {
                        _combatEngine_ready = true;
                    }
                }
            }
        }

        public void SubmitTargetTwos(CombatTargetSecondaries targets)
        {
            lock (SyncLockTargetTwos) //Lock is the keyword in C# that will ensure one thread is executing a piece of code at one time.
            {
                if (!_target_2_by_civ.ContainsKey(targets.OwnerID))
                {
                    _target_2_by_civ[targets.OwnerID] = targets;
                }

                List<int> outstandingTargets = _assets.Select(assets => assets.OwnerID).ToList();

                lock (_target_2_by_civ)
                {
                    foreach (int civId in _target_2_by_civ.Keys)
                    {
                        _ = outstandingTargets.Remove(civId);
                    }

                    if (outstandingTargets.Count == 0)
                    {
                        _combatEngine_ready = true;
                    }
                }
            }
        }

        public void ResolveCombatRound()
        {
            string _text = "";
            string _newline = Environment.NewLine;
            bool _combatWriteDirectly = true;

            lock (_orders)
            {
                Running = true;

                //if (orders.ord == "999")
                //{

                //}

                //RunningTargetOne = true; // 2025-02-08

                _assets.ForEach(a => a.CombatID = CombatID); // assign combatID for each asset _assets

                CalculateEmpireStrengths();

                _text = "Step_3194:; _roundNumber = " + _roundNumber
                    + "; AllSidesStandDown() = " + AllSidesStandDown()
                    + "; IsCombatOver = " + IsCombatOver
                    ;
                if (_combatWriteDirectly) Console.WriteLine(_text);
                _combatEngine_full_Report += _newline + _text;
                //GameLog.Core.CombatDetails.DebugFormat(_text);
                //_text = "Step_3001: _roundNumber = {0}, AllSidesStandDown() = {1}, IsCombatOver ={2}", _roundNumber, AllSidesStandDown(), IsCombatOver);

                RechargeWeapons();
                ResolveCombatRoundCore(); // call to AutomatedCombatEngine's CombatResolveCombatRoundCore

                //if (GameContext.Current.GameOptions.BorgPlayable == EmpirePlayable.Yes)
                //{
                PerformAssimilation();
                //}


                _text = "Step_3194:; " + _sectorString + " _combatId = " + CombatID + " > ResolveCombatRound - at PerformRetreat";
                if (_combatWriteDirectly)
                    Console.WriteLine(_text);
                _combatEngine_full_Report += _newline + _text;
                //GameLog.Core.CombatDetails.DebugFormat(_text);

                PerformRetreat();

                _text = "Step_3196:; " + _sectorString + " _combatId = " + CombatID + " > ResolveCombatRound - at UpdateOrbitals";
                if (_combatWriteDirectly)
                    Console.WriteLine(_text);
                _combatEngine_full_Report += _newline + _text;
                //GameLog.Core.CombatDetails.DebugFormat(_text);

                UpdateOrbitals();

                _text = "Step_3197:; " + _sectorString + "_combatId = " + CombatID + " > If IsCombatOver = " + IsCombatOver
                    + " > then increment round number " + _roundNumber
                    ;
                //if (_combatWriteDirectly) Console.WriteLine(_text);
                _combatEngine_full_Report += _newline + _text;
                //GameLog.Core.CombatDetails.DebugFormat(_text);
                //_text = "Step_3001: If IsCombatOver  = {0} then increment round number {1} to {2}", IsCombatOver, _roundNumber, _roundNumber + 1);

                _text = "Step_3198:; _roundNumber = " + _roundNumber
                    + "; AllSidesStandDown() = " + AllSidesStandDown()
                    + "; IsCombatOver = " + IsCombatOver
                    ;
                if (_combatWriteDirectly) Console.WriteLine(_text);
                _combatEngine_full_Report += _newline + _text;
                //GameLog.Core.CombatDetails.DebugFormat(_text);

                _roundNumber++;

                if (!IsCombatOver)
                {
                    //_text = "Step_3001: incrementing - round number {0} to {1}", _roundNumber, _roundNumber + 1);
                    _roundNumber++;
                }
                _orders.Clear();
            }

            SendUpdates();  // each each turn



            DoSitRepsAboutCombat(_assets);

            //_text = "Step_3001: ResolveCombatRound Sent SendUpdates then call RemoveDefeatedPlayers()");
            RemoveDefeatedPlayers();

            //_roundNumber++; // 2025-02-08

            RunningTargetOne = true;
            RunningTargetTwo = false;
            Running = false;
            //_text = "Step_3001: IsCombatOver ={0} for AsychHelper", IsCombatOver);
            if (IsCombatOver)
            {
                _text = "Step_3090:; now IsCombatOver = TRUE so invoked AsyncHelper" + " ";
                if (_combatWriteDirectly) Console.WriteLine(_text);
                _combatEngine_full_Report += _newline + _text;
                //GameLog.Core.CombatDetails.DebugFormat(_text);

                AsyncHelper.Invoke(_combatEndedCallback, this);
            }
            _target_2_by_civ.Clear();
            _target_1_by_civ.Clear();
        }

        private void DoSitRepsAboutCombat(List<CombatAssets> _assets)//, List<Civilization> _friendlyCivs)
        {
            string _text = "Step_3077:; begin DoSitRepsAboutCombat..";
            bool _combatWriteDirectly = true;

            if (_combatWriteDirectly) Console.WriteLine(_text);

            //if (!_allreadySitRepDONE && _leftSideCiv.Key == "BORG")
            //{

            //    _allreadySitRepDONE = true;

            if (_assets[0] == null)
            {
                return;
            }

            if (_assets[1] == null)
            {
                return;
            }

            //if (_assets[2] != null)
            //{
            //    Debugger.Break();
            //}

            MapLocation _loc = _assets[0].Location;
            //List<Civilization> _leftSideCivs = _assets[0].Owner.ToList();
            Civilization _leftSideCiv = _assets[0].Owner;
            Civilization _rightSideCiv = _assets[1].Owner;
            CivilizationManager _leftSideCivM = GameContext.Current.CivilizationManagers[_leftSideCiv.CivID];
            CivilizationManager _rightSideCivM = GameContext.Current.CivilizationManagers[_rightSideCiv.CivID];

            List<CombatAssets> _leftSideAssets = new List<CombatAssets>();
            List<CombatAssets> _rightSideAssets = new List<CombatAssets>();

            if (_leftSideCiv.IsHuman)
            {
                //Debugger.Break();
            }


            foreach (var item in _assets)
            {
                if (item.OwnerID == _leftSideCiv.CivID)
                {
                    _leftSideAssets.Add(item);
                }
                else
                {
                    _rightSideAssets.Add(item);
                }
            }


            string _allFriendlyAssetsText = "";
            foreach (var item in _leftSideAssets)
            {
                if (item.Station != null)
                {
                    string _ownerString = item.Station.Owner.ShortName;
                    if (_ownerString.Length > 15)
                    {
                        _ownerString = _ownerString.Substring(0, 14) + ".";
                    }

                    while (_ownerString.Length < 16)
                    {
                        _ownerString += " ";
                    }
                    _allFriendlyAssetsText =
                        /*_newline + */"Red Alert at " + item.Sector.Location
                        + " > " + _ownerString
                        + " > Hull= " + item.Station.HullIntegrity
                        + ", Shields= " + item.Station.ShieldIntegrity

                        + " > STATION > " + item.Station.Name

                        //+ _newline
                        ;
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));

                }

                if (item.Ships_Destroyed.Count > 0) { /*_allFriendlyAssetsText += _newline + "> DESTROYED friendly ships: " + _newline*/; }
                foreach (var _ship in item.Ships_Destroyed)
                {
                    _allFriendlyAssetsText = CreateShipText(_ship, out string _shipText) + " > destroyed";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Red));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Red));
                }

                if (item.Ships_Escaped.Count > 0) { /*_allFriendlyAssetsText += _newline + "> ESCAPED friendly ships: " + _newline*/; }
                foreach (var _ship in item.Ships_Escaped)
                {
                    _allFriendlyAssetsText = CreateShipText(_ship, out string _shipText);// + " > escaped";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));
                }

                if (item.Ships_Assimilated.Count > 0) { /*_allFriendlyAssetsText += _newline + "> ASSIMILATED friendly ships: " + _newline*/; }
                foreach (var _ship in item.Ships_Assimilated)
                {
                    _allFriendlyAssetsText = CreateShipText(_ship, out string _shipText);// + " > assimilated";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));
                }

                if (item.Ships_Combat.Count > 0) { /*_allFriendlyAssetsText += _newline + "> Ships_Combat Friendly: " + _newline*/; }
                foreach (var _ship in item.Ships_Combat)
                {
                    _allFriendlyAssetsText = CreateShipText(_ship, out string _shipText) + " > alive";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));
                }

                //if (item.Ships_NonCombat.Count > 0) { _allFriendlyAssetsText += _newline + "> Ships_NonCombat Friendly: "/* + _newline*/; }
                foreach (var _ship in item.Ships_NonCombat)
                {
                    _allFriendlyAssetsText = CreateShipText(_ship, out string _shipText) + " > alive";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allFriendlyAssetsText, "", "", SitRepPriority.Yellow));
                }
            }

            string _allHostileAssetsText = "";
            foreach (var item in _rightSideAssets)
            {
                if (item.Station != null)
                {
                    string _ownerString = item.Owner.ShortName;
                    if (_ownerString.Length > 15)
                    {
                        _ownerString = _ownerString.Substring(0, 14) + ".";
                    }

                    while (_ownerString.Length < 16)
                    {
                        _ownerString += " ";
                    }

                    _allHostileAssetsText =
                        /*_newline + */"Red Alert at " + item.Sector.Location
                        + " > " + _ownerString

                        + " > Hull= " + item.Station.HullIntegrity
                        + ", Shields= " + item.Station.ShieldIntegrity
                        + " > STATION > " + item.Station.Name

                        ;
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                }

                //if (item.Ships_Destroyed.Count > 0) { _allHostileAssetsText += _newline + "> DESTROYED Hostile Ships: "/* + _newline*/; }
                foreach (var _ship in item.Ships_Destroyed)
                {
                    _allHostileAssetsText = CreateShipText(_ship, out string _shipText) + " > destroyed";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Red));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Red));
                }

                //if (item.Ships_Escaped.Count > 0) { _allHostileAssetsText += _newline + "> ESCAPED Hostile Ships : "/* + _newline*/; }
                foreach (var _ship in item.Ships_Escaped)
                {
                    _allHostileAssetsText = CreateShipText(_ship, out string _shipText) + " > escaped";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                }

                //if (item.Ships_Assimilated.Count > 0) { _allHostileAssetsText += _newline + "> ASSIMILATED Hostile Ships : "/* + _newline*/; }
                foreach (var _ship in item.Ships_Assimilated)
                {
                    _allHostileAssetsText = CreateShipText(_ship, out string _shipText) + " > assimilated";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                }

                //if (item.Ships_Combat.Count > 0) { _allHostileAssetsText += _newline + "> Ships_Combat Hostile: "/* + _newline*/; }
                foreach (var _ship in item.Ships_Combat)
                {
                    _allHostileAssetsText = CreateShipText(_ship, out string _shipText) + " > alive";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                }

                //if (item.Ships_NonCombat.Count > 0) { _allHostileAssetsText += _newline + "> Ships_NonCombat Hostile: "/* + _newline*/; }
                foreach (var _ship in item.Ships_NonCombat)
                {
                    _allHostileAssetsText = CreateShipText(_ship, out string _shipText) + " > alive";
                    _leftSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                    _rightSideCivM.SitRepEntries.Add(new ReportEntry_CoS(_rightSideCiv, _loc, _allHostileAssetsText, "", "", SitRepPriority.Yellow));
                }
            }
            _text = "Step_309e:; end DoSitRepsAboutCombat..";
            if (_combatWriteDirectly)
                Console.WriteLine(_text);
        }


        public bool AllSidesStandDown() // ??? do we no longer care what the orders are - no longer have a second chance at setting orders?
        {
            string _text = "";
            //_text = "Step_3001: Now AllsideStandDown ={0} based on combat orders", AllSidesStandDown());
            string _newline = Environment.NewLine;
            bool _combatWriteDirectly = true;

            foreach (CombatAssets civAssets in _assets)
            {
                // Combat ships
                if (civAssets.Ships_Combat.Select(unit => GetCombatOrder(unit.Source)).Any(order => order == CombatOrder.Engage
                    || order == CombatOrder.Rush // Ships_Combat
                    || order == CombatOrder.Transports
                    || order == CombatOrder.Formation
                ))
                {
                    _text = "Step_3091:; Combat ships - AllSidesStandDown is false";
                    if (_combatWriteDirectly) Console.WriteLine(_text);
                    _combatEngine_full_Report += _newline + _text;
                    GameLog.Core.CombatDetails.DebugFormat(_text);
                    return false;
                }
                // Non-combat ships
                if (civAssets.Ships_NonCombat.Select(unit => GetCombatOrder(unit.Source)).Any(order => order == CombatOrder.Engage
                    || order == CombatOrder.Rush // Ships_NonCombat
                    || order == CombatOrder.Transports
                    || order == CombatOrder.Formation
                ))
                {
                    _text = "Step_3092:; NON Combat ships - AllSidesStandDown is false";
                    if (_combatWriteDirectly) Console.WriteLine(_text);
                    _combatEngine_full_Report += _newline + _text;
                    GameLog.Core.CombatDetails.DebugFormat(_text);

                    return false;
                }
                // Station
                if ((civAssets.Station != null)
                        && (GetCombatOrder(civAssets.Station.Source) == CombatOrder.Engage
                        || GetCombatOrder(civAssets.Station.Source) == CombatOrder.Transports
                        || GetCombatOrder(civAssets.Station.Source) == CombatOrder.Rush // Station
                        || GetCombatOrder(civAssets.Station.Source) == CombatOrder.Formation
                        ))
                {
                    _text = "Step_3093:; Station - AllSidesStandDown is false";
                    if (_combatWriteDirectly) Console.WriteLine(_text);
                    _combatEngine_full_Report += _newline + _text;
                    GameLog.Core.CombatDetails.DebugFormat(_text);

                    return false;
                }
            }
            _text = "Step_3098:; AllSidesStandDown is true";
            if (_combatWriteDirectly) Console.WriteLine(_text);
            _combatEngine_full_Report += _newline + _text;
            GameLog.Core.CombatDetails.DebugFormat(_text);
            return true;
        }

        public void SendInitialUpdate()
        {
            string _text = "Step_3007:; cEngine > Called SendInitalUpdate to now call SendUpdates()";
            //bool _combatWriteDirectly = true;

            //if (_combatWriteDirectly) 
            //    Console.WriteLine(_text);


            //_combatEngine_full_Report += _newline + _text;
            //GameLog.Core.CombatDetails.DebugFormat(_text);

            SendUpdates(); // SendInitialUpdate
        }

        protected void SendUpdates()
        {
            Civilization _leftSideCiv;

            //List<CombatAssets> _friendlyAssets = new List<CombatAssets>(); // only CombatAssets
            List<CombatAssets> _hostileAssets = new List<CombatAssets>(); // only CombatAssets

            //List<CombatAssets> _leftOutAssets = new List<CombatAssets>();

            string _text = "Step_3010:; cEngine > SendUpdates > _assets.Count= " + _assets.Count; // Step_3020 is enough
                                                                                                  //if (_combatWriteDirectly) 
                                                                                                  //    Console.WriteLine(_text);
            bool _combatWriteDirectly = true;
            string _newline = Environment.NewLine;

            MapLocation _loc = _assets.First().Location;
            string _loc_string = GameEngine.LocationString(_loc.ToString());

            //IAppContext _appContext = AppContext.Current;

            //CivilizationManager _leftSideCivM = GameContext.Current.CivilizationManagers[/*AppContext.GetData CombatWindow*/_appContext.LocalPlayer.CivID];


            //CombatHelper.CivName_GetOthers(_hostileAssets.ToList());
            //CombatHelper.CivFirePowerText_GetOthers(_hostileAssets.ToList());
            //_combatEngine_full_Report += _newline + _text;
            //bool _allreadySitRepDONE = false;

            //foreach (CombatAssets asset in _assets)
            //{
            //    GameLog.Core.Combat.DebugFormat("asset of {0} in sector", asset.Owner.Key);
            //}
            //_combatEngine_full_Report += _newline + _text; // > less output !!
            //GameLog.Core.CombatDetails.DebugFormat(_text);

            _leftSideCiv = _assets[0].Owner;

            foreach (CombatAssets _assets_left_side in _assets) // _assets is list of
                                                                // current player (friend) assets so one list for our friends, friend's and other's asset are in asset (not _assets)
            {
                //_friendlyAssets.Clear();
                //_hostileAssets.Clear();

                //_leftSideCiv = _assets_left_side.Owner; // see above

                //if (_assets_left_side.Owner == GameContext.Current.)
                //{
                CivilizationManager _leftSideCivM = GameContext.Current.CivilizationManagers[_leftSideCiv.CivID];
                //}


                _text = "Step_3003:; " + _loc_string + " > cEngine > SendUpdates > for " + _assets_left_side.Owner.Key;
                // Step_3020 is enough

                List<CombatAssets> _friendlyAssets = new List<CombatAssets>();

                //if (_combatWriteDirectly) 
                Console.WriteLine(_text);

                //if (_friendlyAssets.Contains(_assets_left_side))  // otherwise it is _rightSideAssets  !!
                //{
                //    //_friendlyAssets.Add(_assets_left_side);
                //    //_friendlyAssets.Distinct().ToList();
                //    continue;
                //}
                //else
                //{
                _friendlyAssets.Add(_assets[0]);
                _friendlyAssets.Distinct().ToList();
                //}

                //if (CombatHelper.WillFightAlongside(_leftSideCiv, _assets_left_side.Owner))
                //{
                //    _friendlyAssets.Add(_assets_left_side);
                //    //_friendlyAssets = _friendlyAssets.Distinct().ToList();
                //    _text = "Step_3113:; " + _loc_string + " > cEngine > one assets added to > _friendlyAssets for "
                //        + _assets_left_side.Owner.Key
                //        + " > " + _assets_left_side.All_info_CombatAssets;
                //    Console.WriteLine(_text);

                //}
                //else
                //{
                //    _hostileAssets.Add(_assets_left_side);
                //    _hostileAssets = _hostileAssets.Distinct().ToList();
                //    _text = "Step_3115:; " + _loc_string
                //        + " > cEngine >  one assets added to > _hostileAssets.Count= "
                //        + GameEngine.Do_x_String(12, _hostileAssets.Count.ToString())
                //        + " > " + _assets_left_side.All_info_CombatAssets
                //        ;
                //    Console.WriteLine(_text);
                //}

                //_friendlyAssets.Add(_assets_left_side);

                //_friendlyAssets = _hostileAssets;

                _friendlyAssets.Distinct().ToList();
                _hostileAssets.Distinct().ToList();

                _text = "Step_3013:; " + _loc_string + " > cEngine > SendUpdates > _assets.Count= " + _assets.Count;
                // Step_3020 is enough

                //if (_combatWriteDirectly) 
                Console.WriteLine(_text);

                _text = "Step_3111:; " + _loc_string + " > cEngine > assets added to > _friendlyAssets for "
                    + GameEngine.Do_x_String(12, _assets_left_side.Owner.Key)
                    + " > " + _assets_left_side.All_info_CombatAssets;
                Console.WriteLine(_text);

                // on each looping arbitrary one side or the other is 'friendly' for combatwindow right and left side

                if (_assets_left_side.Owner.IsHuman)
                {
                    //Debugger.Break();
                }

                int _civDurability = 0;
                foreach (CombatAssets _otherAssets in _assets) // _assets is all combat assest in sector while "_otherAssets" is not of type "friendly" first asset
                {

                    if (_otherAssets == _assets_left_side)  // otherwise it is _rightSideAssets  !!
                    {
                        continue;
                    }

                    if (CombatHelper.WillFightAlongside(_leftSideCiv, _otherAssets.Owner))
                    {
                        //if (_friendlyAssets)
                        _friendlyAssets.Add(_otherAssets);
                        _friendlyAssets = _friendlyAssets.Distinct().ToList();
                        //_text = "Step_3113:; " + _loc_string + " > cEngine > one assets added to > _friendlyAssets for " + _otherAssets.Owner.Key
                        //    + " > " + _otherAssets.All_info_CombatAssets;
                        //Console.WriteLine(_text);

                    }
                    else
                    {
                        if (!_friendlyAssets.Contains(_otherAssets))
                        {
                            _hostileAssets.Add(_otherAssets);
                            _hostileAssets = _hostileAssets.Distinct().ToList();
                            _text = "Step_3117:; " + _loc_string
                                + " > cEngine > assets added to >  _hostileAssets for "
                                + GameEngine.Do_x_String(12, _otherAssets.Owner.Key)
                                + " > " + _otherAssets.All_info_CombatAssets;
                            Console.WriteLine(_text);
                        }
                    }

                    //if (_combatWriteDirectly)
                    //    Console.WriteLine(_text);
                    //}

                    // Distinct and 
                    _friendlyAssets = _friendlyAssets.Distinct().ToList();
                    _hostileAssets = _hostileAssets.Distinct().ToList();

                    List<string> _civNameList = new List<string>();
                    List<string> _civStatusList = new List<string>();
                    List<Civilization> _civList = new List<Civilization>();
                    foreach (var item in _hostileAssets)
                    {
                        _civNameList.Add(item.Owner.Name);
                        _civList.Add(GameContext.Current.Civilizations[item.Owner.CivID]);
                    }

                    _civList = _civList.Distinct().ToList();
                    _civNameList = _civNameList.Distinct().ToList();

                    //Debugger.Break();

                    foreach (var item in _civList)
                    {
                        Diplomat _diplomat = Diplomat.Get(item);
                        string _status = _diplomat.GetForeignPower(GameContext.Current.Civilizations[item.CivID]).DiplomacyData.Status.ToString();
                        //ForeignPower _foreignPower = _diplomat.GetForeignPower(item.Owner);

                        _civStatusList.Add(_status);
                    }

                    _civStatusList = _civStatusList.Distinct().ToList();


                    //string _civName1 = "";
                    //string _civName2 = "";
                    //string _civName3 = "";
                    //string _civName4 = "";

                    //string _civStatus2 = "";
                    //string _civStatus3 = "";
                    //string _civStatus4 = "";

                    //string _civInsigniaOther1 = "BlackInsignia";
                    //string _civInsigniaOther2 = "BlackInsignia";
                    //string _civInsigniaOther3 = "BlackInsignia";
                    //string _civInsigniaOther4 = "BlackInsignia";

                    //Debugger.Break();

                    //for (int i = 0; i < _civNameList.Count; i++)
                    //{
                    //    if (_civNameList[i] != null)
                    //    {
                    //        switch (i)

                    //        //if (i == 0) 
                    //        {
                    //            case 0:
                    //                _civName1 = _civNameList[i];
                    //                _civInsigniaOther1 = _civNameList[i];
                    //                _civInsigniaOther1 = _civInsigniaOther1.Replace(" ", "");
                    //                break;
                    //            //}
                    //            //if (i == 1)
                    //            //{
                    //            case 1:
                    //                _civName2 = _civNameList[i];
                    //                _civInsigniaOther2 = _civNameList[i]; _civInsigniaOther2 = _civInsigniaOther2.Replace(" ", "");
                    //                _civStatus2 = _civStatusList[i - 1];
                    //                //Civ_right_2_Status = _civStatus2;
                    //                break;
                    //            //}
                    //            //if (i == 2)
                    //            //{
                    //            case 2:
                    //                _civName3 = _civNameList[i];
                    //                _civInsigniaOther3 = _civNameList[i - 1]; _civInsigniaOther3 = _civInsigniaOther3.Replace(" ", "");
                    //                //_civStatus3 = Civ_right_3_Status;
                    //                break;
                    //            //}
                    //            //if (i == 3)
                    //            //{
                    //            case 3:
                    //                _civName4 = _civNameList[i];
                    //                _civInsigniaOther4 = _civNameList[i - 1]; _civInsigniaOther4 = _civInsigniaOther4.Replace(" ", "");
                    //                //_civStatus4 = Civ_right_4_Status;
                    //                break;
                    //        }
                    //    }
                    //}
                }

                //CombatHelper.CivName_GetOthers(_hostileAssets.ToList());
                CombatHelper.CivFirePowerText_GetOthers(_hostileAssets.ToList());

                //goto AfterCalculate_CivStrength_and_Durability;

                foreach (CombatAssets _civAsset in _assets.Distinct().ToList())
                {
                    _text = "Step_3002:; beginning calculating empireStrengths for "
                        + _assets_left_side.Owner.Key
                        //+ "{0} , current value =  for {0} {1} ({2}) = {3}", )

                        ;
                    //if (_combatWriteDirectly) Console.WriteLine(_text);
                    //_combatEngine_full_Report += _newline + _text;

                    int _currentCivStrength = 0;
                    _civDurability = 0;

                    foreach (CombatAssets cs in _assets)  // only combat ships
                    {
                        //_text = "Step_3001: calculating empireStrengths"
                        //    + " for Ship.Owner=" + cs.Owner.Key
                        //    + " and Empire= " + _civAsset.Owner.Key
                        //    ;
                        //if (_combatWriteDirectly) Console.WriteLine(_text);
                        //_combatEngine_full_Report += _newline + _text;

                        // for all > calculate EmpireStrength etc.
                        if (cs.Owner.Key == _civAsset.Owner.Key)
                        {
                            //_text = "Step_3001: calculating empireStrengths for Ship.Owner = {0} and Empire {1}", cs.Owner.Key, civ.Owner.ToString());

                            foreach (CombatUnit ship in cs.Ships_Combat)
                            {
                                _currentCivStrength += ship.Firepower;
                                _civDurability += CalculateStrength_CombatShip_in_CombatEngine(ship);
                                //_text = "Step_3001: added Firepower into {0} for {1} {2} ({3}) = {4}",
                                //    civ.Owner.Key, ship.Source.ObjectID, ship.Source.Name, ship.Source.Design, ship.FirePower);
                            }

                            foreach (CombatUnit ship in cs.Ships_NonCombat)
                            {
                                //_currentCivStrength += ship.Firepower;
                                _civDurability += CalculateStrength_CombatShip_in_CombatEngine(ship);
                                //_text = "Step_3001: added Firepower into {0} for {1} {2} ({3}) = {4}",
                                //    civ.Owner.Key, ship.Source.ObjectID, ship.Source.Name, ship.Source.Design, ship.FirePower);
                            }

                            if (cs.Station != null)
                            {
                                _currentCivStrength += cs.Station.Firepower;
                                _civDurability += cs.Station.Firepower + cs.Station.HullStrength + cs.Station.ShieldStrength;
                            }

                            if (_empireStrengths.Any(e => e.Key == cs.Owner.CivID))
                            {
                                ;
                                // already exist
                            }
                            else
                            {
                                try
                                {

                                    _empireStrengths.Add(_civAsset.Owner.CivID, _currentCivStrength);
                                    _civDurabilities.Add(_civAsset.Owner.CivID, _civDurability);
                                }
                                catch
                                {

                                }
                            }
                        }
                    }
                    //to often
                    //_text = "Step_3030:; " + _sectorString + "SendUpdates: _currentCivStrength = " + _currentCivStrength + " for " + _civAsset.Owner.Key;
                    //if (_combatWriteDirectly) Console.WriteLine(_text);
                    //_combatEngine_full_Report += _newline + _text;
                    //GameLog.Core.CombatDetails.DebugFormat(_text);

                    //_assets_left_side = _assets_left_side;



                    //string _civ2 = "";
                    //        if (update.Civ_right_2_Name != "")
                    //        {
                    //            _civ2 = update.Civ_right_2_Name;
                    //        }

                    //        string _civ3 = "";
                    //        if (update.Civ_right_3_Name != "")
                    //        {
                    //            _civ3 = update.Civ_right_3_Name;
                    //        }

                    //        string _civ4 = "";
                    //        if (update.Civ_right_4_Name != "")
                    //        {
                    //            _civ4 = update.Civ_right_4_Name;
                    //        }

                    //bool _allreadySitRepDONE = false;
                }

                foreach (var item in _civDurabilities)
                {
                    //_text = "Step_3082:; " + _sectorString + " > Durability for " + item.Key

                    //    + " = " + item.Value;
                    //Console.WriteLine(_text);


                    _text = "Step_3020:; " + _sectorString
                        + " > cEngine > SendUpdates for  "
                        + GameEngine.Do_x_String(14, GameContext.Current.CivilizationManagers[item.Key].Civilization.Key)
                        + " > Durability=  " + item.Value
                        ;
                    //if (_combatWriteDirectly) 
                    Console.WriteLine(_text);
                    //;
                }

                //AfterCalculate_CivStrength_and_Durability:;

                List<CombatAssets> _leftOutAssets = new List<CombatAssets>();
                foreach (CombatAssets _missedAsset1 in _assets)
                {
                    if (!_friendlyAssets.Contains(_missedAsset1)
                        && !_hostileAssets.Contains(_missedAsset1))
                    {
                        _leftOutAssets.Add(_missedAsset1);
                        Debugger.Break();
                    }
                }

                foreach (CombatAssets friendlyAsset in _friendlyAssets)
                {
                    foreach (CombatAssets missedAsset2 in _leftOutAssets)
                    {
                        IDiplomacyData diplomacyData = GameContext.Current.DiplomacyData[missedAsset2.Owner, friendlyAsset.Owner];
                        if (diplomacyData.Status == ForeignPowerStatus.OwnerIsMember ||
                            diplomacyData.Status == ForeignPowerStatus.CounterpartyIsMember ||
                            diplomacyData.Status == ForeignPowerStatus.Allied)
                        {
                            _friendlyAssets.Add(missedAsset2);
                            Debugger.Break();
                        }
                    }
                }
                //}

                //_allSidesStandDown = true; // cheat

                CombatUpdate update = new CombatUpdate(
                    CombatID,
                    _roundNumber,
                    _allSidesStandDown,
                    _leftSideCiv,
                    _loc,
                    _friendlyAssets,
                    _hostileAssets
                    );

                //AsyncHelper.Invoke(_updateCallback, this, update);

                // to often
                //_text = "Step_3041:; new CombatUpdate for " + _leftSideCiv;
                //if (_combatWriteDirectly) Console.WriteLine(_text);
                //_combatEngine_full_Report += _newline + _text;
                // sends data back to combat window

                // ToDo>try to build in here the Sitreps
                //if (_assets_left_side.Ships_Destroyed.Count > 0)
                //    _destroyedString = ", some ships got destroyed"
                //        ;
                //if (_assets_left_side.Ships_Escaped.Count > 0)
                //    _escapedString = ", some ships escaped"
                //        ;
                //if (_assets_left_side.Ships_Combat.Count > 0)
                //    _combatString = ", combat ships survived"
                //        ;
                //if (_assets_left_side.Ships_NonCombat.Count > 0)
                //    _nonCombatString = ", non-combat ships survived"
                //        ;

                //_text = 
                //    //_assets_left_side.Location.ToString()
                //    /*+ */"Strength " + update.FriendlyEmpireStrength + " vs " + update.AllHostileEmpireStrength
                //    + _escapedString
                //    + _destroyedString
                //    ;

                //GameContext.Current.CivilizationManagers[_leftSideCiv].SitRepEntries.Add(new ReportEntry_CoS(_leftSideCiv, _loc, _text, "", "", SitRepPriority.Red));

                //if (update.Owner.IsHuman)
                //{
                AsyncHelper.Invoke(_updateCallback, this, update);
                //}


                // to often
                //_text = "Step_3048:; _updateCallback for " + _leftSideCiv;
                //if (_combatWriteDirectly) Console.WriteLine(_text);
                //_combatEngine_full_Report += _newline + _text;

            }
        }

        private string CreateShipText(CombatUnit _ship, out string _shipText)
        {
            string _ownerString = _ship.Owner.ShortName;
            if (_ownerString.Length > 15)
            {
                _ownerString = _ownerString.Substring(0, 14) + ".";
            }

            while (_ownerString.Length < 16)
            {
                _ownerString += " ";
            }

            _shipText = /*Environment.NewLine +*/
                "Red Alert at " + _ship.Source.Location
        + " > " + _ownerString
        + " > H: " + GameEngine.Do_x_Digit_String(3, _ship.HullIntegrity.ToString())
        + ", S: " + GameEngine.Do_x_Digit_String(3, _ship.ShieldIntegrity.ToString())
        + " - " + _ship.Source.OrbitalDesign.Key

        + " > " + GameEngine.Do_x_Digit_String(5, _ship.Source.ObjectID.ToString())

        + " - " + _ship.Source.Name /*+ " > "*/;
            return _shipText;
        }



        private int CalculateStrength_CombatShip_in_CombatEngine(CombatUnit cs)
        {
            // UPDATE X 25 June 2019: Do total strength instead of just firepower
            return Convert.ToInt32(Convert.ToDouble(cs.Firepower)
                    + (Convert.ToDouble(cs.ShieldStrength + cs.HullStrength)
                    * (1 + (Convert.ToDouble(cs.Source.OrbitalDesign.Maneuverability) / 0.24 / 100))));
        }


        /// <summary>
        /// Remove the assets of defeated players from the combat
        /// </summary>
        private void RemoveDefeatedPlayers()
        {
            string _text = "";
            bool _combatWriteDirectly = true;
            // CHANGE X
            for (int i = 0; i < _assets.Count; i++)
            {
                _text = "Step_3048:; " + _sectorString + " > Surviving assets for " + _assets[i].Owner.Key + ": " + _assets[i].HasSurvivingAssets;
                Console.WriteLine(_text);
                //GameLog.Core.CombatDetails.DebugFormat(_text);

                if (!_assets[i].HasSurvivingAssets)
                {
                    _text = "Step_3049:; " + _sectorString + " > remove defeated assets for Player " + _assets[i].Owner.Key;
                    Console.WriteLine(_text);
                    //GameLog.Core.CombatDetails.DebugFormat(_text);

                    _assets.RemoveAt(i--);
                }
            }
            _text = "Step_3009:; --------------------";
            if (_combatWriteDirectly) Console.WriteLine(_text);
            _combatEngine_full_Report += Environment.NewLine + _text;
            //GameLog.Core.CombatDetails.DebugFormat(_text);
        }

        private void UpdateOrbitals()
        {
            _assets.ForEach(a => a.UpdateAllSources());
        }

        /// <summary>
        /// Recharges the weapons of all combat ships
        /// </summary>
        protected void RechargeWeapons()
        {
            if (_combatStation != null)
            {
                foreach (CombatWeapon weapon in _combatStation.Item2)
                {
                    weapon.Recharge();
                }
            }
            foreach (Tuple<CombatUnit, CombatWeapon[]> combatShip in _combatShips)
            {
                foreach (CombatWeapon weapon in combatShip.Item2)
                {
                    weapon.Recharge();
                }
            }
        }

        /// <summary>
        /// Calculates the total strength of each side involved in the combat
        /// </summary>
        /// <returns></returns>
        private void CalculateEmpireStrengths()
        {
            _empireStrengths = new Dictionary<int, int> { { 888, 888 } };
            string _text = "";
            string _strength_text = _sectorString + " > Durability ";

            foreach (Tuple<CombatUnit, CombatWeapon[]> _combatShip in _combatShips)
            {
                if (!_empireStrengths.ContainsKey(_combatShip.Item1.Owner.CivID))
                {
                    _empireStrengths[_combatShip.Item1.Owner.CivID] = 0;
                }
                _empireStrengths[_combatShip.Item1.Owner.CivID] += _combatShip.Item1.Source.Fire_Power_Orbital;
            }

            if (_combatStation != null)
            {
                if (!_empireStrengths.ContainsKey(_combatStation.Item1.Owner.CivID))
                {
                    _empireStrengths[_combatStation.Item1.Owner.CivID] = 0;
                }
                _empireStrengths[_combatStation.Item1.Owner.CivID] += _combatStation.Item1.Source.Fire_Power_Orbital;
            }

            _empireStrengths.RemoveWhere(o => o.Key.ToString() == "888");

            foreach (KeyValuePair<int, int> _empire in _empireStrengths)
            {
                _strength_text += " > "
                    + GameContext.Current.CivilizationManagers[_empire.Key].Civilization.Key
                    + "= " + GameEngine.Do_x_Digit_String(5, _empire.Value.ToString())
                    + "  " //+ _empire.Key + " = "+ GameContext.Current.CivilizationManagers[_empire.Key].Civilization.Key;
                    ;
                //Console.WriteLine("Step_3053:; cEngine " + _text);
                //GameLog.Core.CombatDetails.DebugFormat(_text);
                //Civilization civ = GameContext.Current.Civilizations.First(c => c.Name == "Borg");
                //GameContext.Current.CivilizationManagers[_empire.Key]
                //    .SitRepEntries.Add(new ReportEntry_CoS(GameContext.Current.CivilizationManagers[_empire.Key].Civilization
                //    , _assets.First().Location, _text, "", "", SitRepPriority.Red));
                //makes crash !!
                //_empireStrengths.Add(_empire.Key, _empire.Value);
            }
            foreach (KeyValuePair<int, int> _empire in _empireStrengths)
            {
                GameContext.Current.CivilizationManagers[_empire.Key]
                    .SitRepEntries.Add(new ReportEntry_CoS(GameContext.Current.CivilizationManagers[_empire.Key].Civilization
                    , _assets.First().Location, _strength_text, "", "", SitRepPriority.Yellow));
            }
        }

        /// <summary>
        /// Performs the assimilation of ships that have been assimilated
        /// </summary>
        private void PerformAssimilation()
        {
            Civilization borg = GameContext.Current.Civilizations.First(c => c.Name == "Borg");

            foreach (CombatAssets assets in _assets)
            {
                foreach (CombatUnit assimilatedShip in assets.Ships_Assimilated)
                {
                    Civilization assimilatedCiv = assimilatedShip.Owner;
                    CivilizationManager targetEmpire = GameContext.Current.CivilizationManagers[assimilatedCiv];
                    Universe.Colony assimiltedCivHome = targetEmpire.HomeColony;
                    int gainedResearchPoints = assimiltedCivHome.Research_Net;
                    Universe.Sector destination = CombatHelper.CalculateRetreatDestination(assets);
                    Ship ship = (Ship)assimilatedShip.Source;
                    ship.Owner = borg;
                    Fleet newfleet = ship.CreateFleet();
                    newfleet.Location = destination.Location;
                    newfleet.Owner = borg;
                    newfleet.SetOrder(FleetOrders_All.IdleOrder.Create()); // Ships_Assimilated
                                                                           //if (newfleet.Order == null)
                                                                           //{
                                                                           //    newfleet.SetOrder(FleetOrders_All.AvoidOrder.Create());
                                                                           //}
                    ship.IsAssimilated = true;
                    ship.Scrap = false;  // it's assimilated, not scrapped
                    newfleet.Name = "Assimilated Assets";
                    GameContext.Current.CivilizationManagers[borg].Research.UpdateResearch(gainedResearchPoints);

                    string _text = _sectorString
                        + " > Ship assimilated: " + ship.ObjectID + " * " + ship.Name + " * ( " + ship.Design + " )";

                    // Detailed_Log(_text);
                    Console.WriteLine("Step_3029:; " + _text);
                    //GameLog.Core.CombatDetails.DebugFormat("Step_3021:;" + _text);
                    //Detailed_Log(_sectorString + "Assimilated Assets: {0} {1}, Owner = {2}, OwnerID = {3}, Fleet.OwnerID = {4}, Order = {5} gainedResearchPoints ={6}",
                    //    ship.ObjectID, ship.Name, ship.Owner, ship.OwnerID, newfleet.OwnerID, newfleet.Order, gainedResearchPoints);

                    GameContext.Current.CivilizationManagers[assimilatedCiv].SitRepEntries.Add(new ReportEntry_CoS(assimilatedCiv, ship.Location, _text, "", "", SitRepPriority.Red));
                    //GameContext.Current.CivilizationManagers[assimilatedCiv].SitRepEntries.Add(new ShipAssimilatedSitRepEntry(assimilatedCiv, ship.Location, _text));

                    //for Borg only: 
                    _text += ": We gained " + gainedResearchPoints + " research points";
                    GameContext.Current.CivilizationManagers[borg].SitRepEntries.Add(new ReportEntry_CoS(borg, ship.Location, _text, "", "", SitRepPriority.Yellow));
                    //GameContext.Current.CivilizationManagers[borg].SitRepEntries.Add(new ShipAssimilatedSitRepEntry(borg, ship.Location, _text));

                }
            }
        }

        /// <summary>
        /// Moves ships that have escaped to their destinations
        /// </summary>
        protected void PerformRetreat()
        {
            try // CHANGE X
            {
                string _text = "Step_3093:; " + _sectorString + " cEngine > _combatId = " + CombatID + " > PerformRetreat begins";
                Console.WriteLine(_text);
                //GameLog.Core.CombatDetails.DebugFormat(_text);

                foreach (CombatAssets assets in _assets)
                {
                    Universe.Sector destination = CombatHelper.CalculateRetreatDestination(assets);

                    if (destination == null)
                    {
                        continue;
                    }
                    if (assets.Ships_Escaped.Count() > 0)
                    {
                        foreach (CombatUnit shipStats in assets.Ships_Escaped)
                        {
                            ((Ship)shipStats.Source).Fleet.Location = destination.Location;
                            _text = "Step_3025:; " + _sectorString + " > PerformRetreat: retreating "
                                //+ ((Ship)shipStats.Source).Fleet.ObjectID + " " 
                                + ((Ship)shipStats.Source).Fleet.Name
                                + " to " + destination.Location.ToString();
                            Console.WriteLine(_text);
                            //GameLog.Core.CombatDetails.DebugFormat(_text);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                string _text = "Step_3027:; " + _sectorString + "##### Problem at PerformRetreat" + Environment.NewLine + e;
                Console.WriteLine(_text);
                GameLog.Core.CombatDetails.DebugFormat(_text);
                //((Ship)shipStats.Source).Fleet.ObjectID, ((Ship)shipStats.Source).Fleet.Name, destination.Location.ToString(), e);
            }
        }

        /// <summary>
        /// Returns the <see cref="CombatAssets"/> that belong to the given <see cref="Civilization"/>
        /// </summary>
        /// <param name="owner"></param>
        /// <returns></returns>
        protected CombatAssets GetAssets(Civilization owner)
        {
            return _assets.Find(a => a.Owner == owner);
        }

        /// <summary>
        /// Gets the order assigned to the given <see cref="Orbital"/>
        /// </summary>
        /// <param name="source"></param>
        /// <returns></returns>
        protected CombatOrder GetCombatOrder(Orbital source)
        {
            CombatOrder _localOrder = CombatOrder.Engage;

            if (!source.IsMobile) _localOrder = CombatOrder.Engage;
            if (source.HullStrength.CurrentValue < source.HullStrength.Maximum / 5)  // Hull below 20%
                _localOrder = CombatOrder.Retreat;
            if (source.IsCombatant) return CombatOrder.Engage; // 
            if (source.Sector.Owner == source.Owner) return CombatOrder.Hail; // Non-Combatant ships

            //try

            //{

            //    Detailed_Log(_sectorString + "Try Get Order for " + source.ObjectID + " " + source.Name + " " + source.Design.Name);
            //    //if(orders[source.OwnerID].GetOrder(source) == CombatOrder.)

            //    _localOrder = orders[source.OwnerID].GetOrder(source);
            //    //_localOrder = orders[orders.Count-1].GetOrder(source);
            //    Detailed_Log(_sectorString + "Got Order for " + source.ObjectID + " " + source.Name + " " + source.Design.Name
            //        + " -> order = " + orders[source.OwnerID].GetOrder(source));
            //    return _localOrder; // this is the class CombatOrder.BORG (or FEDERATION or.....) that comes from public GetCombatOrder() in CombatOrders.cs
            //}
            //catch //(Exception e)
            //{
            //    //if (source.Owner.IsHuman == false)
            //    //{
            //    //    // Gamelog works but makes no sense ... or "nothing to win" with this error message (Example: Scout, before Engage, here fails 
            //    Detailed_Log(_sectorString + "Returning Engage due to > Unable to get order for " + source.ObjectID + " " + source.Name + " " + source.Design.Name + " " + source.Owner.Name
            //        /*+ _newline + e*/);
            //    _localOrder = CombatOrder.Engage;
            //    //}
            //    //GameLog.LogException(e);
            //}

            //Detailed_Log(_sectorString + "Setting order for " + source.ObjectID + " " + source.Name + " " + source.Design.Name 
            //    + " (Owner= " + source.Owner.Name + ") > " + _localOrder.ToString());
            return _localOrder; //CombatOrder.Engage; // not set to retreat because easy retreat in automatedCE will take ship out of combat by default
        }

        //private void Detailed_Log(string _rep)
        //{
        //    Console.WriteLine(_rep);
        //    GameLog.Core.CombatDetails.DebugFormat(_rep);
        //}

        //public void SetCombatOrder(Orbital source, CombatOrder order)
        //{
        //    Dictionary<int, CombatOrder> dictionary = new Dictionary<int, CombatOrder>();
        //    dictionary.Add( source.ObjectID, order);
        //    orders[source.OwnerID].Add(source.OwnerID, dictionary);
        //}

        protected Civilization GetTargetOne(Orbital source)
        {
            string _text = "";
            if (_target_1_by_civ.Keys.Contains(source.OwnerID))
            {
                _text = "Step_3021:; "
                    + _sectorString + " > GetTargetOne = " + _target_1_by_civ[source.OwnerID].GetTargetOne(source)
                    + " ( 888 = only return fire, 777 = no target)"
                    ;//if (targetCiv == null)  
                Console.WriteLine(_text);
                //GameLog.Core.CombatDetails.DebugFormat(_text);
                //if(source !=null)
                return _target_1_by_civ[source.OwnerID].GetTargetOne(source);
            }
            else
            {
                return CombatHelper.GetDefault_OnlyReturnFireCiv_888();
            }
        }
        protected Civilization GetTargetTwo(Orbital source)
        {
            if (_target_2_by_civ.Keys.Contains(source.OwnerID))
            {
                string _text = "Step_3022:; " + _sectorString + " > GetTargetTwo = " + _target_2_by_civ[source.OwnerID].GetTargetTwo(source);
                Console.WriteLine(_text);
                //GameLog.Core.CombatDetails.DebugFormat(_text);
                return _target_2_by_civ[source.OwnerID].GetTargetTwo(source);
            }
            else
            {
                return CombatHelper.GetDefault_OnlyReturnFireCiv_888();
            }
        }

        protected abstract void ResolveCombatRoundCore();
        protected string Combat_Automated_full_Report => _combatEngine_full_Report;


    }
}

