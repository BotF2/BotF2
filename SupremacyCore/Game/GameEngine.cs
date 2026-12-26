// File:GameEngine.cs
// Copyright (c) 2007 Mike Strobel
//
// This source code is subject to the terms of the Microsoft Reciprocal License (Ms-RL).
// For details, see <http://www.opensource.org/licenses/ms-rl.html>.
//
// All other rights reserved.

//using C5;
using Supremacy.AI;
using Supremacy.Annotations;
using Supremacy.Buildings;
//using Supremacy.Client.Audio;
using Supremacy.Collections;
using Supremacy.Combat;
using Supremacy.Data;
using Supremacy.Diplomacy;
using Supremacy.Economy;
using Supremacy.Entities;
using Supremacy.Intelligence;
using Supremacy.Orbitals;
using Supremacy.Resources;
using Supremacy.Tech;
using Supremacy.Types;
using Supremacy.Universe;
using Supremacy.Utility;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;

//using System.Media;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;


namespace Supremacy.Game
{
    /// <summary>
    /// The turnnumber processing engine used in the _game.
    /// </summary>
    public partial class GameEngine
    {
        public static bool Do_Debugger_breaks => true;
        public static string Played_or_Tested_Civ()
        {
            return "FEDERATION";
        }
        public static bool AI_IsPlayer_AI_Controlled
        {
            get
            {
                return true;
            }

            //return false;
        }

        //public int _tn = 0;  // internal use // Turn Number

        //private readonly MusicPlayer _musicPlayer;
        //private readonly SoundPlayer _soundPlayer_System;

        public readonly List<CivValue> CivValueList = new List<CivValue>();
        public readonly List<CivRank> CivRankList = new List<CivRank>();

        //public int AAASpecialWidth1;  // resize images in Game to a player's setting outside
        //public int AAASpecialHeight1;



        #region Public Members

        /// <summary>
        /// Occurs when the current turnnumber phase has changed.
        /// </summary>
        public event TurnPhaseEventHandler TurnPhaseChanged;

        /// <summary>
        /// Occurs when the current turnnumber phase has finished.
        /// </summary>
        public event TurnPhaseEventHandler TurnPhaseFinished;

        /// <summary>
        /// Occurs when _combat is starting.
        /// </summary>
        public event CombatEventHandler CombatOccurring;

        /// <summary>
        /// Occurs when an invasion is starting.
        /// </summary>
        public event InvasionEventHandler InvasionOccurring;

        /// <summary>
        /// Occurs when a Fleet moves to a new location.
        /// </summary>
        public event EventHandler<ParameterEventArgs<Fleet>> FleetLocationChanged;

        public object GameContent { get; private set; }
        public object AppContext { get; private set; }

        #endregion

        //#region Private Members
        /// <summary>
        /// Blocks the execution of the turnnumber processing engine while waiting on players
        /// to submit _combat orders.
        /// </summary>
        private readonly ManualResetEvent CombatReset = new ManualResetEvent(false);
        //#endregion

        //#region OnTurnPhaseChanged() Method
        /// <summary>
        /// Raises the <see cref="TurnPhaseChanged"/> event.
        /// </summary>
        /// <param name="game">The current _game.</param>
        /// <param name="_phase">The current turnnumber _phase.</param>
        private void OnTurnPhaseChanged(GameContext _game, TurnPhase _phase)
        {
            if (_phase != TurnPhase.SendUpdates)
            {
                foreach (Scripting.ScriptedEvent scriptedEvent in _game.ScriptedEvents)
                {
                    //if (GameContext.Current.TurnNumber >= 1)
                    scriptedEvent.OnTurnPhaseStarted(_game, _phase);
                }
            }

            TurnPhaseChanged?.Invoke(_phase);
        }
        //#endregion

        //#region OnTurnPhaseFinished() Method
        /// <summary>
        /// Raises the <see cref="TurnPhaseChanged"/> event.
        /// </summary>
        /// /// <param name="_game">The current _game.</param>
        /// <param name="_phase">The turnnumber _phase that just finished.</param>
        private void OnTurnPhaseFinished(GameContext _game, TurnPhase _phase)
        {
            if (_phase != TurnPhase.SendUpdates)
            {
                foreach (Scripting.ScriptedEvent scriptedEvent in _game.ScriptedEvents)
                {
                    if (GameContext.Current.TurnNumber > 2)
                    {
                        scriptedEvent.OnTurnPhaseFinished(_game, _phase);
                    }
                }
            }

            TurnPhaseFinished?.Invoke(_phase);
        }
        //#endregion

        //#region OnFleetLocationChanged() Method
        /// <summary>
        /// Raises the <see cref="FleetLocationChanged"/> event.
        /// </summary>
        /// <param name="fleet">A Fleet whose Location just changed.</param>
        private void OnFleetLocationChanged(Fleet fleet)
        {
            FleetLocationChanged?.Invoke(this, new ParameterEventArgs<Fleet>(fleet));
        }
        //#endregion

        #region DoTurn() Method
        /// <summary>
        /// Perform turnnumber processing for the specified _game context.
        /// </summary>
        /// <param name="_game">The _game context.</param>
        public void DoTurn([NotNull] GameContext _game)
        {
            string _text;
            bool _gamelog_bool = false;
            bool _writeDirectly = true;

            if (_game == null)
            {
                _text = "Game might have broken due to long lack of activity";

                _text = "There is NOT a _game anymore - maybe due to a long lack of Activity"
                        + Environment.NewLine + Environment.NewLine + "*** Please restart the _game !"
                        //+ _newline + _newline + "*** or rename the fake file 'XNA31_ok_OFF.info' to 'XNA31_ok.info'"
                        //+ _newline + _newline + "For Coders: Make sure you have fill the \\Resources folder"
                        ;
                _ = MessageBox.Show(_text, "WARNING", MessageBoxButton.OK);
                throw new ArgumentNullException("_game");
            }

            _text = "Step_0705:; " + DateTime.Now + " ...Do_C_Turn_UnitAI in GameEngine.cs  ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            HashSet<Fleet> _fleets;

            GameContext.PushThreadContext(_game);

            try { Do_10_ScriptedEvents(_game); }
            finally { _ = GameContext.PopThreadContext(); }

            //try  // Scripted Events ...
            //{
            //    _text = "Step_0710:; ...Scripted Events > beginning from Turn x on ...";
            //    if (_writeDirectly) Console.WriteLine(_text);
            //    if (_gamelog_bool)
            //        GameLog.Core.GeneralDetails.DebugFormat(_text);

            //    List<Scripting.ScriptedEvent> eventsToRemove = _game.ScriptedEvents.Where(o => !o.CanExecute).ToList();
            //    foreach (Scripting.ScriptedEvent eventToRemove in eventsToRemove)
            //    {
            //        _ = _game.ScriptedEvents.Remove(eventToRemove);
            //    }

            //    //Update If we've reached turnnumber x, start running scripted events
            //    if (GameContext.Current.TurnNumber >= 1) // Scripted Events ... from Turn x on
            //    {
            //        foreach (Scripting.ScriptedEvent scriptedEvent in _game.ScriptedEvents)
            //        {
            //            scriptedEvent.OnTurnStarted(_game);
            //        }
            //    }

            //    _fleets = _game.Universe.Find<Fleet>();

            //    foreach (Fleet _fleet in _fleets)
            //    {
            //        _fleet.LocationChanged += HandleFleetLocationChanged;
            //    }
            //}
            //finally { _ = GameContext.PopThreadContext(); }


            _text = "Step_0715:; " + DateTime.Now + " > next > Do_11_PreTurnOperations...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.PreTurnOperations);
            GameContext.PushThreadContext(_game);

            try { Do_11_PreTurnOperations(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.PreTurnOperations);


            //_text = "Step_0720: ...beginning SpyOperations...";
            //if (_writeDirectly) Console.WriteLine(_text);
            //GameLog.Core.GeneralDetails.DebugFormat(_text);

            //OnTurnPhaseChanged(_game, TurnPhase.SpyOperations);
            //GameContext.PushThreadContext(_game);
            //try { DoSpyOperations(); } //?? do we need _game in the constructor ??
            //finally { GameContext.PopThreadContext(); }
            //OnTurnPhaseFinished(_game, TurnPhase.SpyOperations);


            _text = "Step_0725:; " + DateTime.Now + " > next > Do_12_Fleet_Handling...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.FleetMovement);
            GameContext.PushThreadContext(_game);

            try { Do_12_FleetHandling(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.FleetMovement);


            // DoSabotage is part of DiplomatAI - we just Sabotage non-Allies

            //_text = "Step_0728:; next > Sabotage...";
            //if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            //try { DoSabotage(_game); }
            //finally { _ = GameContext.PopThreadContext(); }
            //OnTurnPhaseFinished(_game, TurnPhase.Sabotage);


            _text = "Step_0730:; " + DateTime.Now + " > next > Do_13_Diplomacy...";
            if (_writeDirectly) Console.WriteLine(_text);


            OnTurnPhaseChanged(_game, TurnPhase.Diplomacy);
            GameContext.PushThreadContext(_game);
            try { Do_13_Diplomacy(); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.Diplomacy);


            _text = "Step_0735:; " + DateTime.Now + " > next >  Do_15_Combat...";
            if (_writeDirectly) Console.WriteLine(_text);


            OnTurnPhaseChanged(_game, TurnPhase.Combat);
            GameContext.PushThreadContext(_game);
            try { Do_15_Combat(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.Combat);


            _text = "Step_0740:; " + DateTime.Now + " > next > Do_16_PopulationGrowth ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.PopulationGrowth);
            GameContext.PushThreadContext(_game);
            try { Do_16_Population(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.PopulationGrowth);


            _text = "Step_0745:; " + DateTime.Now + " > next > Do_17_Research ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.Research);
            GameContext.PushThreadContext(_game);
            try { Do_17_Research(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.Research);


            _text = "Step_0750:; " + DateTime.Now + " > next > Do_18_Scrapping ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.Scrapping);
            GameContext.PushThreadContext(_game);
            try { Do_18_Scrapping(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.Scrapping);


            _text = "Step_0755:; " + DateTime.Now + " > next > Do_19_Maintenance ...";
            if (_writeDirectly)
                Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.Maintenance);
            GameContext.PushThreadContext(_game);
            try { Do_19_Maintenance(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.Maintenance);


            _text = "Step_0760:; " + DateTime.Now + " > next > Do_20_ShipProduction ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.ShipProduction);
            GameContext.PushThreadContext(_game);
            try { Do_20_ShipProduction(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.ShipProduction);


            // test 2022-07-17 Production after ShipProduction
            _text = "Step_0765:; " + DateTime.Now + " > next > Do_21_Production ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.Production);
            GameContext.PushThreadContext(_game);
            try { Do_21_Production(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.Production);


            _text = "Step_0770:; " + DateTime.Now + " > next > Do_22_Trade ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.Trade);
            GameContext.PushThreadContext(_game);
            try { Do_22_Trade(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.Trade);

            //GameLog.Core.GeneralDetails.DebugFormat("...beginning Intelligence...");

            //OnTurnPhaseChanged(_game, TurnPhase.Intelligence);
            //GameContext.PushThreadContext(_game);
            //try { DoIntelligence(_game); }
            //finally { GameContext.PopThreadContext(); }
            //OnTurnPhaseFinished(_game, TurnPhase.Intelligence);


            _text = "Step_0775:; " + DateTime.Now + " > next > Do_23_Morale ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.Morale);
            GameContext.PushThreadContext(_game);
            try { Do_23_Morale(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.Morale);


            _text = "Step_0780:; " + DateTime.Now + " > next > Do_24_MapUpdates ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.MapUpdates);
            GameContext.PushThreadContext(_game);
            try { Do_24_MapUpdates(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.MapUpdates);


            _text = "Step_0785:; " + DateTime.Now + " > next > Do_25_PostTurnOperations ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            OnTurnPhaseChanged(_game, TurnPhase.PostTurnOperations);
            GameContext.PushThreadContext(_game);
            try { Do_25_PostTurnOperations(_game); }
            finally { _ = GameContext.PopThreadContext(); }
            OnTurnPhaseFinished(_game, TurnPhase.PostTurnOperations);


            _text = "Step_0790:; " + DateTime.Now + " > next > SendUpdates ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);
            OnTurnPhaseChanged(_game, TurnPhase.SendUpdates);


            _text = "Step_0795:; " + DateTime.Now + " > next > PushThreadContext ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);
            GameContext.PushThreadContext(_game);
            try
            {
                foreach (Scripting.ScriptedEvent scriptedEvent in _game.ScriptedEvents)
                {
                    //if (GameContext.Current.TurnNumber >= 50)
                    scriptedEvent.OnTurnFinished(_game);
                }

            }
            finally { _ = GameContext.PopThreadContext(); }



            _text = "Step_0797:; " + DateTime.Now + " > next > HandleFleetLocationChanged ...";
            if (_writeDirectly) Console.WriteLine(_text);
            //if (_gamelog_bool)
            //    GameLog.Core.GeneralDetails.DebugFormat(_text);

            _fleets = _game.Universe.Find<Fleet>();
            foreach (Fleet fleet in _fleets)
            {
                fleet.LocationChanged -= HandleFleetLocationChanged;
            }
        }

        #endregion DoTurn

        #region DoScriptedEvents() Method

        private void Do_10_ScriptedEvents(GameContext _game)
        {
            bool _writeDirectly = true;

            string _text = "Step_0710:; ...Scripted Events > beginning from Turn x on ...";
            if (_writeDirectly) Console.WriteLine(_text);
            bool _gamelog_bool = false;
            if (_gamelog_bool)
                GameLog.Core.GeneralDetails.DebugFormat(_text);

            List<Scripting.ScriptedEvent> eventsToRemove = _game.ScriptedEvents.Where(o => !o.CanExecute).ToList();
            foreach (Scripting.ScriptedEvent eventToRemove in eventsToRemove)
            {
                _ = _game.ScriptedEvents.Remove(eventToRemove);
            }

            //Update If we've reached turnnumber x, start running scripted events
            if (GameContext.Current.TurnNumber >= 1) // Scripted Events ... from Turn x on
            {
                foreach (Scripting.ScriptedEvent scriptedEvent in _game.ScriptedEvents)
                {
                    scriptedEvent.OnTurnStarted(_game);
                }
            }

            HashSet<Fleet> _fleets = _game.Universe.Find<Fleet>();

            //_fleets = _game.Universe.Find<Fleet>();

            foreach (Fleet fleet in _fleets)
            {
                fleet.LocationChanged += HandleFleetLocationChanged;
            }
        }
        #endregion DoScriptedEvents() Method



        #region HandleFleetLocationChanged() Method
        private void HandleFleetLocationChanged(object sender, EventArgs e)
        {
            Fleet fleet = sender as Fleet;
            if (fleet != null)
            {
                OnFleetLocationChanged(fleet);
            }
        }
        #endregion
        private static List<T> Shuffle<T>(List<T> list)
        {
            var rng = new Random();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[j];
                list[j] = list[i];
                list[i] = tmp;
            }
            return list;
        }
        //#region DoPreTurnOperations() Method
        private void Do_11_PreTurnOperations(GameContext _game)
        {

            HashSet<CivilizationManager> _civManagers = GameContext.Current.CivilizationManagers.ToHashSet();
            //HashSet<Fleet> _fleets = _objects.OfType<Fleet>().ToHashSet();

            string _text;
            string _pre_turn_text = "";
            string _newline = Environment.NewLine;

            Reset_Items(_game);

            //bool _addGermanText = AddGermanText_GameEngine();

            //_text += "Step_9282:; " + DateTime.Now + _text;
            Console.WriteLine("Step_9282:; " + DateTime.Now + " > Next: SitRepEntries.Clear()");

            foreach (CivilizationManager _civM in GameContext.Current.CivilizationManagers)
            {
                _civM.SitRepEntries.Clear();
                //_text += "Step_9282:; " + DateTime.Now + _text;
                //Console.WriteLine("Step_9282:; " + DateTime.Now + " > SitRepEntries.Clear()");

                //Assault_Accumulate_Location_1_Handle(_civM);

                _civM.DestroyOfShipOrdered = false;
            }
            //{
            //    //GameContext.PushThreadContext(_game);

            //}

            ConcurrentStack<Exception> errors = new ConcurrentStack<Exception>();

            CivilizationKeyedMap<Diplomat> diplomatCheck = _game.Diplomats;

            Console.WriteLine("Step_1152:; ...Do_11_PreTurnOperations");

            HashSet<Orbital> _all_orbitals = _game.Universe.Find<Orbital>();
            foreach (Orbital item in _all_orbitals)
            {
                item.Fire_Power_Orbital = OrbitalHelper.Fire_power_calculated(item);
                _text = "Step_1051:; OnTurnBegin= "
                    + UnitAI.CreateShipText(item as Ship, out string _fleet_text)
                //+ " ( _station? )"
                //+ " > _fleet.Order?.OnTurnBeginning()"
                //+ " - Name= " + _civM.Civilization
                //+ _newline
                ;
                _pre_turn_text += Environment.NewLine + _text;
                //Console.WriteLine(_text);

                //                _item.Order?.OnTurnBeginning();
                //SitReps_for_Fleets(_fleet);
            }

            //Console.WriteLine("Step_1154:; resetting items...");
            ////_ = ParallelForEach(objects, _item =>
            //foreach (var item in objects)
            //{
            //    //GameContext.PushThreadContext(_game);
            //    // GameLog.Core.General.DebugFormat("next _item will be: ID = {0}, Name = {1}", _item.ObjectID, _item.Name);
            //    try
            //    {
            //        // GameLog.Core.General.DebugFormat("_item: ID = {0}, Name = {1} is trying to reset", _item.ObjectID, _item.Name);
            //        item.Reset();
            //        // works well but gives hidden info
            //        // GameLog.Core.General.DebugFormat("_item: ID = {0}, Name = {1} is successfully resetted", _item.ObjectID, _item.Name);
            //    }
            //    catch (Exception e)
            //    {
            //        _text = "Step_1156:; ### Object = _item.Reset() at Do_11_PreTurnOperations > crashed for ID= " + item.ObjectID
            //            + " - Name= " + item.Name
            //            ;
            //        Console.WriteLine(_text);
            //        GameLog.Core.General.ErrorFormat(_text);
            //        Debugger.Break();
            //        _errors.Push(e);
            //    }
            //    finally
            //    {

            //        GameContext.PushThreadContext(_game);
            //    }
            //}
            //// jump over and break here
            ////Debugger.Break();
            ////;
            ////});


            //if (!_errors.IsEmpty)
            //{
            //    foreach (var err in _errors)
            //    {
            //        _text = "Step_1157:; ERROR > " + err.Message + err.StackTrace;
            //        Console.WriteLine(_text);
            //        GameLog.Core.General.DebugFormat(_text);

            //        Debugger.Break();
            //    }

            //    //throw new AggregateException(_errors);   // avoid crashes = stopps for player as much as possible !
            //}

            //_errors.Clear();

            // PreTurn CivManagers
            foreach (CivilizationManager _civM in GameContext.Current.CivilizationManagers)
            {
                //lock (_civM)
                //{


                bool _bool_is_human = _civM.Civilization.IsHuman;

                if (_civM.Civilization.Key == "ZALKONIANS")
                {
                    //Debugger.Break();
                }
                //_text = "Step_1151:; Pre_Turn For= " + _civM.Civilization
                //    //+ " - Name= " + _civM.Civilization
                //    + _newline
                //    ;
                //Console.WriteLine(_text);
                //GameContext.PushThreadContext(_game);
                //_civM.Sit RepEntries.Clear();



                Civ_Fire_Power_Space(_civM);

                //_text = "Step_1151:;"
                //    //+ " > Pre_Turn For= * " + _civM.Civilization
                //    + " * > Fire_Power_Space= " + _civM.FirePowerSpace
                //;

                //Console.WriteLine(_text);

                if (_bool_is_human == true)
                {
                    _text = "Debugger.Break();";
                    //Debugger.Break();
                }
                // _civM.FirePowerSpace
                //List<Ship> _combatant_ships = GameContext.Current.Universe.FindOwned<Ship>(_civM.Civilization)
                //    .Where(s => s.IsCombatant).ToList();
                //int _int = 0;
                //foreach (Ship ship in _combatant_ships)
                //{
                //    _int += ship.Fire_Power_Ship;
                //    //
                //    //Debugger.Break();
                //}
                //_civM.FirePowerSpace = _int;

                // _civM.Locations_To_Explore


                //List<Fleet> _ownFleets = new List<Fleet>();
                //try
                //{
                //List<Fleet> _ownFleets = GameContext.Current.Universe.FindOwned<Fleet>(_civM.Civilization)
                //    .Where(f => f.CanMove /*&& !f.Route.IsEmpty*/).ToList();
                //}
                //catch (Exception e)
                //{
                //    //if (_fleet != null)
                //    //{
                //    //    _text = "Step_2211:; "
                //    //        + "_fleet.ObjectId= " + _fleet.ObjectID
                //    //        + "" + _fleet.Name
                //    //        + "" + _fleet.ClassName
                //    //        + " > error=" + e
                //    //        ;
                //    //    Console.WriteLine(_text);
                //    Debugger.Break();
                //    Console.WriteLine(e);
                //    //GameLog.Client.General.ErrorFormat("_fleet.ObjectId ={0} {1} {2} error ={3}", _fleet.ObjectID, _fleet.Name, _fleet.ClassName, e);
                //}




                //    List<MapLocation> _possible_locations_to_explore = new List<MapLocation>(); // locations need less storage
                //    List<Sector> _possible_sectors_to_explore = new List<Sector>();
                //    int _radius = 2;
                //Expand_Radius:;

                Find_Locations_To_Explore(_civM);

                //Find_Locations_To_NOT_Build_Stations(_civM);

                Find_Locations_To_Build_Stations(_civM);

                //_text = "Step_1152:;"
                _text = "Step_1155:;"
                    + " Locations(Counted) for _To_Explore= " + GameEngine.Do_x_Digit_String(2, _civM.Locations_To_Explore.Count.ToString())
                    + ", for _To_Build_Stations= " + GameEngine.Do_x_Digit_String(2, _civM.Locations_To_Build_Stations.Count.ToString())
                    + ", for _To_NOT_Build_Stations.Count= " + GameEngine.Do_x_Digit_String(2, _civM.Locations_To_NOT_Build_Stations.Count.ToString())
                    + " for= " + _civM.Civilization + " > Fire_Power_Space=" + _civM.FirePowerSpace;
                //Console.WriteLine(_text);
                _pre_turn_text += Environment.NewLine + _text;

                if (_bool_is_human == true)
                {
                    //Debugger.Break();
                }

            }

            Console.WriteLine(_pre_turn_text + _newline + "End of Do_11_PreTurn");

            _text = "Debugger.Break();";
            //Debugger.Break();
            //_text = "End of Do_11_PreTurn";
        }

        private void Find_Locations_To_Build_Stations(CivilizationManager _civM)
        {
            string _text = _civM.Civilization.Key;

            int _radius = 3 + GameContext.Current.TurnNumber / 10;

            List<MapLocation> _locations_to_NOT_build_stations = new List<MapLocation>();
            List<MapLocation> _available_locations_to_build_stations = new List<MapLocation>();

            bool _bool_is_human = _civM.Civilization.IsHuman;

            List<Sector> _check_sectors = MapHelper.GetSectorsWithinRadius(_civM.HomeSystem.Sector, _radius).ToList();

            foreach (var _sector in _check_sectors)
            {

                if (_sector.IsOwned && _sector.Owner.CivID == _civM.CivilizationID)
                //&& _sector.System == null
                {
                    _locations_to_NOT_build_stations.Add(_sector.Location);
                    if (_bool_is_human)
                        Report_Sector_Message(_sector, " > no building > isOwned by ourself");
                    continue;
                }

                //if (!_sector.IsOwned
                //        && _sector.System == null)
                //{
                //    _locations_to_NOT_build_stations.Add(_sector.Location);
                //}

                if (_sector.System != null
                    && _sector.System.StarType == StarType.BlackHole)
                {
                    _locations_to_NOT_build_stations.Add(_sector.Location);
                    if (_bool_is_human)
                        Report_Sector_Message(_sector, " > no building > BlackHole  ");
                    break;
                }

                if (_sector.Station != null)
                {
                    _locations_to_NOT_build_stations.Add(_sector.Location);
                    if (_bool_is_human)
                        Report_Sector_Message(_sector, " > no building > has already a _station  ");
                    continue;
                }

                if (_sector.System != null && _sector.System.Colony != null
                    && _sector.System.Colony.Owner.IsEmpire) // Ownership can change !
                {
                    _locations_to_NOT_build_stations.Add(_sector.Location);
                    if (_bool_is_human)
                        Report_Sector_Message(_sector, " > no building > has an Empire's _colony  ");
                    continue;
                }

                if (_bool_is_human == true)
                {
                    //Report_Sector(_sector);

                    //Debugger.Break();
                }

                if (!_civM.Locations_To_NOT_Build_Stations.Contains(_sector.Location))
                {
                    _available_locations_to_build_stations.Add(_sector.Location);
                    if (_bool_is_human)
                        Report_Sector_Message(_sector, " > available for building  ");
                }




                _locations_to_NOT_build_stations = _locations_to_NOT_build_stations.Distinct().ToList();

            }

            _available_locations_to_build_stations = _available_locations_to_build_stations.Distinct().ToList();
            //_civM.Locations_To_Build_Stations = _available_locations_to_build_stations;

            //if (_bool_is_human)
            //    Report_Locations_To_Build_Stations(_civM);

            //_text = "Step_6681:; GameEngine > _available_locations_to_build_station"
            //        + "  > found > " + _available_locations_to_build_stations.Count
            //        + " for " + _civM.Civilization
            //        ;

            //Console.WriteLine(_text);

            //Debugger.Break();

            //List<Station> _own_stations = new List<Station>();
            List<Station> _own_stations = GameContext.Current.Universe.FindOwned<Station>(_civM.Civilization).ToList();

            foreach (var _item in _own_stations)
            {
                _check_sectors = MapHelper.GetSectorsWithinRadius(_item.Sector, 2).ToList();

                foreach (var _sector in _check_sectors)
                {
                    _locations_to_NOT_build_stations.Add(_sector.Location);
                    Report_Sector_Message(_sector, " no building > next to an own _station");
                }
            }

            _locations_to_NOT_build_stations = _locations_to_NOT_build_stations.Distinct().ToList();

            _civM.Locations_To_NOT_Build_Stations = _locations_to_NOT_build_stations;

            //_civM.Locations_To_NOT_Build_Stations = _locations_to_NOT_build_stations;

            if (_bool_is_human == true)
            {
                Report_Locations_To_NOT_Build_Stations(_civM);

                GameEngine.DummyCodeComment("Debugger.Break();");
                //Debugger.Break();
            }

            // Merge and populate _civM
            //foreach (var item in _civM.Locations_To_Build_Stations)
            //{
            //    _available_locations_to_build_stations.Add(item);
            //}
            List<MapLocation> _TMP_available_locations_to_build_stations = _available_locations_to_build_stations.Distinct().ToList();

            var _random = new Random();
            //_TMP_available_locations_to_build_stations = 
            List<MapLocation> _TMP2_available_locations_to_build_stations = Shuffle(_TMP_available_locations_to_build_stations);
            //_random.shuffle
            //_random.Shuffle(_TMP_available_locations_to_build_stations).;//.Shuffle();
            //_TMP_available_locations_to_build_stations.

            _civM.Locations_To_Build_Stations.Clear();



            foreach (var _location in _TMP_available_locations_to_build_stations)
            {
                _text = _location.ToString();

                if (!_locations_to_NOT_build_stations.Contains(_location))
                {
                    _civM.Locations_To_Build_Stations.Add(_location);
                }
            }
            Report_Locations_To_Build_Stations(_civM, "finally");
        }

        private void Report_Sector_Message(Sector _sector, string _message)
        {
            if (_sector == null) { return; }

            string _text = "Step_6661:; ..checking > " + SectorString(_sector, out string _sector_text) + _message;

            Console.WriteLine(_text);
        }

        private void Report_Locations_To_NOT_Build_Stations(CivilizationManager _civM)
        {
            string _text = "";

            if (_civM.Locations_To_NOT_Build_Stations == null || _civM.Locations_To_NOT_Build_Stations.Count == 0)
            {
                _text += "Step_6664:; GameEngine > _possible_locations_to_Not_Build_Stations= empty or Count= 0 " + " for " + _civM.Civilization;
                Console.WriteLine(_text);
                return;
            }

            int _count = 0;
            foreach (var item in _civM.Locations_To_NOT_Build_Stations)
            {
                _count += 1;
                _text += "Step_6665:; GameEngine > _possible_locations_to_NOT_Build_Stations= "
                                        + " # " + _count + " > "
                    + GameEngine.LocationString(item.ToString()) + " for " + _civM.Civilization
                    + Environment.NewLine

                    ;
            }
            Console.WriteLine(_text);
        }

        //    private void Find_Locations_To_NOT_Build_Stations(CivilizationManager _civM)
        //    {
        //        List<Fleet> _ownConstructorFleets = new List<Fleet>();
        //        //return; > 
        //        string _text = "Step_6666:; GameEngine > Find_Locations_To_NOT_Build_Stations .. starts .." + " for " + _civM.Civilization;
        //        Console.WriteLine(_text);

        //        _ownConstructorFleets = GameContext.Current.Universe.FindOwned<Fleet>(_civM.Civilization).Where(f => f.IsConstructor).ToList();

        //        List<MapLocation> _possible_locations_to_NOT_build_stations = new List<MapLocation>();
        //        _possible_locations_to_NOT_build_stations.Add(_civM.HomeSystem.Location);
        //        _civM.Locations_To_Build_Stations = _possible_locations_to_NOT_build_stations;

        //        //Debugger.Break();

        //        if (_ownConstructorFleets.Count == 0)
        //        {
        //            return;
        //        }

        //        List<MapLocation> _prior_objects_to_build_stations = new List<MapLocation>();
        //        List<MapLocation> _possible_locations_to_build_stations = new List<MapLocation>();  // unused ??


        //        // _ownfleets for checking stranded ships
        //        List<Fleet> _ownFleets = GameContext.Current.Universe.FindOwned<Fleet>(_civM.Civilization).Where(f => f.CanMove /*&& !f.Route.IsEmpty*/).ToList();

        //        Sector _home_sector = _civM.HomeSystem.Sector;

        //        List<Sector> _availableSectors = new List<Sector> { _home_sector };
        //        List<Sector> _maybeSectors = new List<Sector> { _home_sector };


        //        _civM.Locations_To_Build_Stations = null;
        //        int _i = 0;
        //        int _radius = 3;
        //        bool _bool_is_human = _civM.Civilization.IsHuman;
        //        //string _text = "";
        //        string _newline = Environment.NewLine;

        //        //Sector _homeSector = GameContext.Current.Universe.HomeColonyLookup[_fleet.Owner].Sector;

        //        MapLocation _home_location = _civM.HomeSystem.Location;
        //        int _home_x = _civM.HomeSystem.Location.X;
        //        int _home_y = _civM.HomeSystem.Location.Y;
        //        Quadrant _home_quadrant = _civM.HomeSystem.Quadrant;
        //        int _width_direction = 0;
        //        int _height_direction = 0;

        //        int _map_width = GameContext.Current.Universe.Map.Width;
        //        int _map_heigth = GameContext.Current.Universe.Map.Height;

        //        MapLocation _center = new MapLocation(_map_width / 2, _map_heigth / 2);

        //        switch (_home_quadrant)
        //        {
        //            case Quadrant.Gamma:
        //                _width_direction = 5;
        //                _height_direction = 5;
        //                break;

        //            case Quadrant.Delta:
        //                _width_direction = -5;
        //                _height_direction = 5;
        //                break;

        //            case Quadrant.Alpha:
        //                _width_direction = 5;
        //                _height_direction = -5;
        //                break;

        //            case Quadrant.Beta:
        //                _width_direction = -5;
        //                _height_direction = -5;
        //                break;

        //        }
        //        int _new_x = _home_x + _width_direction;
        //        int _new_y = _home_y + _height_direction;
        //        MapLocation _new_loc = new MapLocation(_new_x, _new_y);

        //        _text = "Step_6671:; GameEngine > _possible_locations_to_Not_Build_Stations > checking > nt= 0 "
        //            + "  > checking " + _new_loc.ToString()
        //            + " for " + _civM.Civilization
        //            ;
        //        Console.WriteLine(_text);

        //        //int _step = 5; // each fifth sector one _station


        //        List<UniverseObject> _objects_around_home = GameContext.Current.Universe.Objects
        //            .Where(s => s.Location != null
        //            && s.ObjectType != UniverseObjectType.Ship
        //            && s.ObjectType != UniverseObjectType.Fleet
        //            //&& s.ObjectType != UniverseObjectType.StarSystem.bla
        //            && s.Sector.Station == null
        //            //&& s.Sector.Owner == null  > not own sectors =  just a few objects left in "not own sectors"
        //            && MapLocation.GetDistance(_home_location, s.Location) < 5 + (GameContext.Current.TurnNumber / 4)
        //            //&& GetDistanceTo(_center, s.Location) < xloc - 3 // but if there is a system + BORG don't colonize... > ToDo 2025-03-16
        //            )  // do not build at the edge of the map
        //               //&& GetDistanceTo(_center, s.Location) < lengthThirdMap)
        //            .ToList();

        //        _text = "Step_6674:; GameEngine > _possible_locations_to_Not_Build_Stations"
        //            + " > checking > " + _objects_around_home.Count + " objects around home location " + _home_location.ToString()
        //            + " for " + _civM.Civilization
        //            ;
        //        Console.WriteLine(_text);

        //        int _distance_to_home = 4;

        //        //Debugger.Break();

        //        if (_bool_is_human == true)
        //        {
        //            Debugger.Break();
        //        }


        //    Expand_distance_to_home:;

        //        //List<Object> _blackholes = new List<object>();
        //        //_i = 0;
        //        foreach (var _obj in _objects_around_home)
        //        {
        //            if (_obj.Sector != null && _obj.Sector.System != null)
        //            {
        //                switch (_obj.Sector.System.StarType)
        //                {
        //                    //case StarType.White:
        //                    //    break;
        //                    //case StarType.Blue:
        //                    //    break;
        //                    //case StarType.Yellow:
        //                    //    break;
        //                    //case StarType.Orange:
        //                    //    break;
        //                    //case StarType.Red:
        //                    //    break;
        //                    //case StarType.Nebula:
        //                    //    break;
        //                    //case StarType.Wormhole:
        //                    //    break;
        //                    //case StarType.NeutronStar:
        //                    //    break;
        //                    //case StarType.RadioPulsar:
        //                    //    break;
        //                    //case StarType.XRayPulsar:
        //                    //    break;
        //                    //case StarType.Quasar:
        //                    //    break;
        //                    case StarType.BlackHole:
        //                        //_blackholes.Add(_obj); // and than ??? // already 
        //                        continue;
        //                        //break;
        //                        //default:
        //                        //    break;
        //                }
        //            }

        //            Report_Sector(_obj.Sector);

        //            if (_bool_is_human == true)
        //            {
        //                Report_Sector(_obj.Sector);
        //            }
        //            //Report_Sector(_obj.Sector);
        //            //_distance_to_home = MapLocation.GetDistance(_home_location, _obj.Location);
        //            if (!_prior_objects_to_build_stations.Contains(_obj.Location)
        //                && MapLocation.GetDistance(_home_location, _obj.Location) < _distance_to_home)
        //            {
        //                if (_obj.Sector != null && _obj.Sector.System != null && _obj.Sector.System.StarType != StarType.BlackHole)
        //                {
        //                    continue;
        //                }

        //                if (_obj.Sector.System.HasColony && !_obj.Sector.System.Colony.Owner.IsEmpire)
        //                {
        //                    continue;
        //                }

        //                _prior_objects_to_build_stations.Add(_obj.Location);
        //                if (_bool_is_human == true)
        //                {
        //                    Report_Sector(_obj.Sector);
        //                    //Debugger.Break();
        //                }
        //            }
        //        }
        //        _distance_to_home += 1;
        //        _prior_objects_to_build_stations.Distinct();


        //        _text = "Step_6671:; GameEngine > _possible_locations_to_Not_Build_Stations"
        //+ "  > _distance_to_home= " + _distance_to_home
        //+ "  > found > " + _prior_objects_to_build_stations.Count
        //+ " for " + _civM.Civilization
        //;
        //        Console.WriteLine(_text);
        //        Debugger.Break();



        //        //if (_prior_objects_to_build_stations.Count < 4)
        //        //{
        //        //    //Debugger.Break();
        //        //    goto Expand_distance_to_home;
        //        //}




        //        //_prior_objects_to_build_stations.Add(_new_loc);
        //        _prior_objects_to_build_stations.Distinct();

        //        if (_prior_objects_to_build_stations.Count > 0)
        //        {
        //            _civM.Locations_To_Build_Stations = _prior_objects_to_build_stations;
        //        }

        //        Report_Locations_To_Build_Stations(_civM);

        //        if (_bool_is_human)
        //        {
        //            //Debugger.Break();
        //        }


        //        //Clear_Locations_To_Build_Stations(_civM);

        //        if (_civM.Locations_To_Build_Stations.Count < 5)
        //        {
        //            //Locations_To_Build_Stations_ADD_by_Grid(_civM);

        //            for (int i = 1; i < 9; i++)
        //            {
        //                _new_x = _home_x + (_width_direction * i);
        //                if (_new_x < 0 || _new_x > _map_width)
        //                {
        //                    return;
        //                }
        //                _new_y = _home_y + (_height_direction * i);
        //                if (_new_y < 0 || _new_y > _map_heigth)
        //                {
        //                    return;
        //                }

        //                _new_loc = new MapLocation(_new_x, _new_y);
        //                Sector _check_sector = new Sector(_new_loc);

        //                List<Sector> _grid_sectors = MapHelper.GetSectorsWithinRadius(_check_sector, 3).ToList();
        //                List<Sector> _provided_sectors = new List<Sector> { _home_sector };

        //                foreach (var item in _grid_sectors)
        //                {
        //                    _provided_sectors.Distinct();

        //                    if (_provided_sectors.Contains(item))
        //                    {
        //                        continue;
        //                    }

        //                    if (item.Station == null)
        //                    {
        //                        continue;
        //                    }

        //                    if (item.Station.OwnerID == _civM.CivilizationID)
        //                    {
        //                        _provided_sectors = MapHelper.GetSectorsWithinRadius(_check_sector, 3).ToList();
        //                        _provided_sectors.Distinct();
        //                    }

        //                    if (item.System != null && item.System.StarType != StarType.BlackHole)
        //                    {
        //                        if (item.System.Colony != null && !item.System.Colony.Owner.IsEmpire
        //                            && !_provided_sectors.Contains(item))
        //                        {
        //                            _civM.Locations_To_Build_Stations.Add(item.Location);
        //                        }
        //                    }

        //                    if (item.System == null && _provided_sectors.Contains(item))
        //                    {
        //                        _civM.Locations_To_Build_Stations.Add(item.Location);
        //                        break; // only select one sector in this area
        //                    }
        //                }
        //            }


        //        }
        //    }

        private void Report_Locations_To_Build_Stations(CivilizationManager _civM, string _message)
        {
            if (_civM.Locations_To_Build_Stations == null)
            {
                return;
            }
            string _text = "";
            int _count = 0;
            foreach (var item in _civM.Locations_To_Build_Stations)
            {
                _count += 1;
                _text += "Step_6665:; possible_locations_to_build_stations= "
                                        + " # " + GameEngine.Do_x_Digit_String(2, _count.ToString()) + " > "
                    + GameEngine.LocationString(item.ToString()) + " for " + _civM.Civilization
                    + " > " + _message
                    + Environment.NewLine

                    ;
            }
            Console.WriteLine(_text);
        }

        //private void Report_Sector(Sector _sector)
        //{
        //    if (_sector == null)
        //    {
        //        return;
        //    }


        //    string _text = "Step_6663:; ..checking > " + SectorString(_sector, out string _sector_text);

        //    Console.WriteLine(_text);
        //}

        private string SectorString(Sector _sector, out string _sector_text)
        {
            _sector_text = "";
            string _star_type = "";
            if (_sector == null)
            {
                return "no _sector available";
            }



            _sector_text = LocationString(_sector.Location.ToString())
                //+ " > Sector " + _sector.Name


                ;

            if (_sector.Owner != null)
            {
                _sector_text += " > Owner= " + _sector.Owner;
            }
            else
            {
                _sector_text += " > Owner= NOBODY";
            }

            if (_sector.System != null)
            {



                if (_sector.System.Colony != null)
                {
                    _sector_text += " ,Colony= " + _sector.System.Colony.Name;
                }
                else
                {
                    _sector_text += " ,Colony= NO";
                }
                _star_type = " ( " + _sector.System.StarType + " )";
            }

            _sector_text += " for Sector= " + _sector.Name + _star_type;

            return _sector_text;
        }

        private void Find_Locations_To_Explore(CivilizationManager _civM)
        {
            List<MapLocation> _possible_locations_to_explore = new List<MapLocation>(); // locations need less storage
            List<Sector> _possible_sectors_to_explore = new List<Sector>();
            int _radius = 2;
            List<Fleet> _ownFleets = GameContext.Current.Universe.FindOwned<Fleet>(_civM.Civilization).Where(f => f.CanMove /*&& !f.Route.IsEmpty*/).ToList();

        Expand_Radius:;

            _possible_sectors_to_explore = MapHelper.GetSectorsWithinRadius(_civM.HomeSystem.Sector, _radius).ToList();
            foreach (var _sector in _possible_sectors_to_explore)
            {
                //Console.WriteLine("Step_6665:; possible_locations_to_explore= " + _i + " > " + _item + " for " + _civM.Civilization);
                if (_civM.MapData.IsExplored(_sector.Location))
                {
                    continue;
                }

                if (DiplomacyHelper.IsTravelAllowed(_civM.Civilization, _sector) == false)
                {
                    continue;
                }

                if (_sector.System != null
                    && _sector.System.StarType == StarType.BlackHole
                    //&& _sector.System.StarType != StarType.XRayPulsar
                    //&& _sector.System.StarType != StarType.NeutronStar
                    //&& _sector.System.StarType != StarType.Quasar
                    //&& _sector.System.StarType != StarType.RadioPulsar
                    //&& _sector.System.StarType != StarType.Wormhole
                    )
                {
                    continue;
                }

                foreach (var item in _ownFleets)
                {
                    if (item.Route != null && item.Route.Waypoints.Count > 0 && item.Route.Waypoints.Last() == _sector.Location)
                    {
                        continue;
                    }
                }
                // old 
                //if (_ownFleets.Any(f => f.Route.Waypoints.Any(wp => _sector.Location == wp)))
                //{
                //    continue;
                //}

                // else
                _possible_locations_to_explore.Add(_sector.Location);
                _possible_locations_to_explore = _possible_locations_to_explore.Distinct().ToList();
            }

            //int _i = 0;



            if (_possible_locations_to_explore.Count < 9)
            {
                _radius += 1;
                goto Expand_Radius;
            }
            else
            {
                _possible_locations_to_explore = _possible_locations_to_explore.Distinct().ToList();
                _civM.Locations_To_Explore = _possible_locations_to_explore;
            }

            //Report_possible_locations_to_explore(_possible_locations_to_explore);
            //foreach (var _item in _possible_locations_to_explore)
            //{
            //    _i += 1;
            //    Console.WriteLine("Step_6663:; possible_locations_to_explore= " + _i + " > " 
            //        +GameEngine.LocationString(_item.ToString()) + " for " + _civM.Civilization);
            //}

            //sectors_to_build_stations

            Report_Locations_To_Explore(_civM);  // list out of _civM
        }

        private void Report_Locations_To_Explore(CivilizationManager _civM)
        {
            if (_civM.Locations_To_Explore == null)
            {
                return;
            }
            string _text = "";
            int _count = 0;
            foreach (var item in _civM.Locations_To_Explore)
            {
                _count += 1;
                _text += "Step_6663:; possible_locations_to_explore= "
                                        + " # " + _count + " > "
                    + GameEngine.LocationString(item.ToString()) + " for " + _civM.Civilization
                    + Environment.NewLine

                    ;
            }
        }

        private void Civ_Fire_Power_Space(CivilizationManager _civM)
        {
            List<Ship> _combatant_ships = GameContext.Current.Universe.FindOwned<Ship>(_civM.Civilization)
                    .Where(s => s.IsCombatant).ToList();

            int _int = 0;
            foreach (Ship ship in _combatant_ships)
            {
                //int _int_ship = ship.ShipDesign.PrimaryWeapon.Damage
                //                + ship.ShipDesign.SecondaryWeapon.Damage;


                _int += ship.Fire_Power_Orbital;
                //_int += ship.Fire_power_calculated();


                if (_civM.Civilization.IsHuman)
                {
                    //Debugger.Break();
                }
                //ship.Fire_power_calculated = _int_ship;
            }
            _civM.FirePowerSpace = _int;
            //_civM.FirePowerSpace = _combatant_ships.Fire_Power_Orbital.Sum();


            //if (_civM.Civilization.IsHuman)
            //{
            //Debugger.Break();
            //}

        }

        //private void Reset_Items(HashSet<UniverseObject> objects)
        private void Reset_Items(GameContext _game)
        {
            HashSet<UniverseObject> _objects = GameContext.Current.Universe.Objects.ToHashSet();

            ConcurrentStack<Exception> _errors = new ConcurrentStack<Exception>();
            string _text = "";

            Console.WriteLine("Step_1154:; resetting items...");
            //_ = ParallelForEach(_objects, _item =>
            foreach (var item in _objects)
            {
                //GameContext.PushThreadContext(_game);
                // GameLog.Core.General.DebugFormat("next _item will be: ID = {0}, Name = {1}", _item.ObjectID, _item.Name);
                try
                {
                    // GameLog.Core.General.DebugFormat("_item: ID = {0}, Name = {1} is trying to reset", _item.ObjectID, _item.Name);
                    item.Reset();
                    // works well but gives hidden info
                    // GameLog.Core.General.DebugFormat("_item: ID = {0}, Name = {1} is successfully resetted", _item.ObjectID, _item.Name);
                }
                catch (Exception e)
                {
                    _text = "Step_1156:; ### Object = _item.Reset() at Do_11_PreTurnOperations > crashed for ID= " + item.ObjectID
                        + " - Name= " + item.Name
                        ;
                    Console.WriteLine(_text);
                    GameLog.Core.General.ErrorFormat(_text);
                    Debugger.Break();
                    _errors.Push(e);
                }
                finally
                {

                    GameContext.PushThreadContext(_game);
                }
            }
            // jump over and break here
            //Debugger.Break();
            //;
            //});


            if (!_errors.IsEmpty)
            {
                foreach (var err in _errors)
                {
                    _text = "Step_1157:; ERROR > " + err.Message + err.StackTrace;
                    Console.WriteLine(_text);
                    GameLog.Core.General.DebugFormat(_text);

                    Debugger.Break();
                }

                //throw new AggregateException(_errors);   // avoid crashes = stopps for player as much as possible !
            }

            _errors.Clear();

            //foreach (CivilizationManager _civM in GameContext.Current.CivilizationManagers)
            //{
            //    //GameContext.PushThreadContext(_game);
            //    _civM.Sit RepEntries.Clear();
            //}

            HashSet<Fleet> allFleets = _game.Universe.Find<Fleet>();
            foreach (Fleet fleet in allFleets)
            {
                fleet.Order?.OnTurnBeginning();
                //SitReps_for_Fleets(_fleet);
            }
            //if (_fleet == null)
            //{
            //    Debugger.Break();
            //    continue;
            //}

            //_fleet.Order?.OnTurnBeginning();

            //foreach (Ship ship in _fleet.Ships)
            //{
            //    //if (!_fleet.Route.IsEmpty) 
            //    _text = GameEngine.LocationString(ship.Location.ToString()) + " > Ship ";
            //    string _design = ship.DesignName + "  ";
            //    while (_design.Length < 28)
            //    {
            //        _design += "_";
            //    }


            //    _text += GameEngine.Do_x_Digit_String( 5, (ship.ObjectID.ToString()) + ": " /*+ " < " */+ _design + " - Maint. " + ship.Design.MaintenanceCost + " > * " + " " + ship.Name + "  * > ";
            //    _text += " " + _fleet.Order;
            //    if (!_fleet.Route.IsEmpty)
            //    {
            //        MapLocation _aim = _fleet.Route.Waypoints.LastOrDefault();
            //        Sector _aimSector = GameContext.Current.Universe.Map[_aim];
            //        _fleet.Order = FleetOrders_All.TravelOrder.Create();
            //        //GameContext.Current.Universe.Find<MapLocation>().TryFindFirstItem(o => o == _aim, out Sector _aimSector);
            //        _text += " # going to " + _aim.ToString() + " named " + _aimSector.Name/* + " (PostTurnOps)"*/;
            //    }

            //    // is here something to do ? 2024-12-29

            //    //if (_fleet.Route.IsEmpty)
            //    //{
            //    //    if (_fleet.Order == FleetOrders_All.EngageOrder)
            //    //    {
            //    //        _fleet.SetOrder(FleetOrders_All.IdleOrder);
            //    //    }
            //    //}

            //    CivilizationManager _civM = GameContext.Current.CivilizationManagers[ship.OwnerID];
            //    CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[0];  // Federation - can be changed

            //    // only own civilization
            //    Console.WriteLine("Step_3583:; Turn " + GameContext.Current.TurnNumber + " > " + _text);
            //    //GameLog.Core.CombatDetails.DebugFormat("Step_3282: " + _text);

            //    _civM.SitRepEntries.Add(new ReportEntry_CoS(_civM.Civilization, ship.Location, _text, "", "", SitRepPriority.Pink));

            //    // all ships shown
            //    //_player_civM.SitRepEntries.Add(new ShipStatusSitRepEntry(_player_civM.Civilization, ship.Location, _rep));
            //} // end of each ship
            //}

            //HashSet<Fleet> _fleets = _game.Universe.Find<Fleet>();

            //foreach (Fleet _fleet in _fleets)
            //{
            //    if (_fleet == null)
            //    {
            //        Debugger.Break();
            //        continue;
            //    }

            //    // that's too much Console.Writeline and why PreTurn ?
            //    //if (_fleet.ObjectID == -1)
            //    //{
            //    //    // for example construction ship destroyed after build is finished ?
            //    //    //Debugger.Break();
            //    //}
            //    //else
            //    //{
            //    //    //_text = "Step_1151:; trying > " + _fleet.ObjectID + " "+ _fleet.Name;
            //    //    //if (_writeDirectly) Console.WriteLine(_text);

            //    //    _text += "Step_1157:; " + UnitAI.CreateUpdateFleetText(_fleet, out string _fleetText)
            //    //        ;
            //    //    //if (_writeDirectly) Console.WriteLine(_text);
            //    //    _allFleetsReport += _newline + _text;
            //    //}
            //    //if (_writeDirectly) Console.WriteLine("Step_1158:; begin of > _allFleetsReport:" + _newline 
            //    //    + _allFleetsReport + _newline
            //    //    + "end of > _allFleetsReport" 
            //    //    );


            //}


            //Debugger.Break();

            //_ = ParallelForEach(_civManagers, _civM_1 =>
            //  {
            foreach (CivilizationManager _civM in GameContext.Current.CivilizationManagers) // foreachCivilizationManager
            {
                //GameContext.PushThreadContext(_game);

                try
                {


                    try
                    {
                        List<SitRepEntry> civSitReps = IntelHelper.SitReps_Temp.Where(o => o.Owner == _civM.Civilization).ToList();

                        if (civSitReps.Count > 0)
                        {
                            foreach (SitRepEntry entry in civSitReps)
                            {
                                _civM.SitRepEntries.Add(entry);
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        _text = "Step_1159:; ERROR > " + e.Message;
                        Console.WriteLine(_text);
                        GameLog.Client.General.ErrorFormat(_text);
                    }
                }
                catch (Exception e)
                {
                    _errors.Push(e);
                    _text = "Step_1158:; ERROR > " + e.Message;
                    Console.WriteLine(_text);
                    //GameLog.Client.General.ErrorFormat("SitRepEntries clear error ={0}", e);
                }
                finally
                {
                    _text = "Step_1153:; " + DateTime.Now + " > Foreach _civM is done for > " + _civM.Civilization.Key;
                    Console.WriteLine(_text);
                    //GameLog.Client.General.DebugFormat(_text);

                    _ = GameContext.PopThreadContext();
                }
                //});
            }
            ;

            //IntelHelper.SitReps_Temp.Clear();

            //turnnumber = GameContext.Current.TurnNumber;

            if (!_errors.IsEmpty)
            {
                throw new AggregateException(innerExceptions: _errors);
            }

            // This block is not guaranteed to be safe for parallel execution.
            //GameContext.PushThreadContext(_game);

            //string _allFleetsReport = "";


        }

        private void SitReps_for_Fleets(Fleet fleet)
        {
            string _text;

            if (fleet == null)
            {
                Debugger.Break();
                return;
            }

            //_fleet.Order?.OnTurnBeginning();

            foreach (Ship ship in fleet.Ships)
            {
                //if (!_fleet.Route.IsEmpty) 
                _text = GameEngine.LocationString(ship.Location.ToString()) + " > Ship ";
                string _design = ship.DesignName + "  ";
                while (_design.Length < 28)
                {
                    _design += "_";
                }


                _text += GameEngine.Do_x_Digit_String(5, ship.ObjectID.ToString())
                    + ": " /*+ " < " */
                    + _design
                    + " - Maint. " + ship.Design.MaintenanceCost
                    + " > * " + " " + ship.Name + "  * > "
                    ;
                _text += " " + fleet.Order;
                if (!fleet.Route.IsEmpty)
                {
                    MapLocation _aim = fleet.Route.Waypoints.LastOrDefault();
                    Sector _aimSector = GameContext.Current.Universe.Map[_aim];
                    fleet.Order = FleetOrders_All.TravelOrder.Create();
                    //GameContext.Current.Universe.Find<MapLocation>().TryFindFirstItem(o => o == _aim, out Sector _aimSector);
                    _text += " # going to " + _aim.ToString() + " named " + _aimSector.Name/* + " (PostTurnOps)"*/;
                }

                // is here something to do ? 2024-12-29

                //if (_fleet.Route.IsEmpty)
                //{
                //    if (_fleet.Order == FleetOrders_All.EngageOrder)
                //    {
                //        _fleet.SetOrder(FleetOrders_All.IdleOrder);
                //    }
                //}

                CivilizationManager _civM = GameContext.Current.CivilizationManagers[ship.OwnerID];
                //CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[0];  // Federation - can be changed

                // only own civilization
                Console.WriteLine("Step_3583:; Turn " + GameContext.Current.TurnNumber + " > " + _text);
                //GameLog.Core.CombatDetails.DebugFormat("Step_3282: " + _text);

                _civM.SitRepEntries.Add(new ReportEntry_CoS(_civM.Civilization, ship.Location, _text, "", "", SitRepPriority.Pink));

                // all ships shown
                //_player_civM.SitRepEntries.Add(new ShipStatusSitRepEntry(_player_civM.Civilization, ship.Location, _rep));
            } // end of each ship
        }


        #region DoPreGameSetup() Method
        public void Do_04_PreGameSetup(GameContext _game)
        {
            ConcurrentStack<Exception> errors = new ConcurrentStack<Exception>();

            string _text;
            bool _writeDirectly = true;

            //_ = ParallelForEach(GameContext.Current.Civilizations, _civ =>
            //  {
            foreach (Civilization civ in GameContext.Current.Civilizations)
            {
                GameContext.PushThreadContext(_game);
                try
                {
                    if (!GameContext.Current.CivilizationManagers.Contains(civ.CivID))
                    {

                        GameContext.Current.CivilizationManagers.Add(new CivilizationManager(_game, civ));
                        GameLog.Core.General.DebugFormat("New _civ added: {0}", civ.Name);
                        MapLocation _loc = GameContext.Current.CivilizationManagers[civ.CivID].HomeSystem.Location;
                        GameContext.Current.CivilizationManagers[civ.CivID].SitRepEntries.Add(
                            new ReportEntry_CoS(civ, _loc, "HomeSystem placed at " + _loc, "", "", SitRepPriority.Gray));
                        // generates a needed first SitRep in initialize SitRepCommentTextBox
                    }
                }
                catch (Exception e)
                {
                    errors.Push(e);
                }
                _ = GameContext.PopThreadContext();
                //});
            }
            ;

            if (!errors.IsEmpty)
            {
                throw new AggregateException(errors);
            }

            Do_24_MapUpdates(_game);

            //GameLog.Print("GameVersion = {0}", GameContext.Current.GameMod.Version);
            GameLog.Core.General.InfoFormat("Step_0900: GameOptions: ---------------------------");
            GameLog.Core.General.InfoFormat("Step_0903: GameOptions:GalaxySize = {0} ({1} x {2})", GameContext.Current.GameOptions.GalaxySize, GameContext.Current.Universe.Map.Width, GameContext.Current.Universe.Map.Height);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0906: GameOptions:GalaxyShape = {0}", GameContext.Current.GameOptions.GalaxyShape);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0913: GameOptions:StarDensity = {0}", GameContext.Current.GameOptions.StarDensity);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0916: GameOptions:PlanetDensity = {0}", GameContext.Current.GameOptions.PlanetDensity);
            GameLog.Core.General.InfoFormat("Step_0920: GameOptions:StartingTechLevel = {0}", GameContext.Current.GameOptions.StartingTechLevel);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0923: GameOptions:MinorRaceFrequency = {0}", GameContext.Current.GameOptions.MinorRaceFrequency);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0926: GameOptions:GalaxyCanon = {0}", GameContext.Current.GameOptions.GalaxyCanon);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0930: GameOptions:---------------------------");
            GameLog.Core.GeneralDetails.DebugFormat("Step_0933: GameOptions:FederationPlayable = {0}", GameContext.Current.GameOptions.FederationPlayable);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0936: GameOptions:RomulanPlayable = {0}", GameContext.Current.GameOptions.RomulanPlayable);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0940: GameOptions:KlingonPlayable = {0}", GameContext.Current.GameOptions.KlingonPlayable);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0943: GameOptions:CardassianPlayable = {0}", GameContext.Current.GameOptions.CardassianPlayable);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0946: GameOptions:DominionPlayable = {0}", GameContext.Current.GameOptions.DominionPlayable);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0950: GameOptions:BorgPlayable = {0}", GameContext.Current.GameOptions.BorgPlayable);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0953: GameOptions:TerranEmpirePlayable = {0}", GameContext.Current.GameOptions.TerranEmpirePlayable);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0956: GameOptions:---------------------------");
            GameLog.Core.GeneralDetails.DebugFormat("Step_0960: GameOptions:FederationModifier = {0}", GameContext.Current.GameOptions.FederationModifier);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0963: GameOptions:RomulanModifier = {0}", GameContext.Current.GameOptions.RomulanModifier);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0966: GameOptions:KlingonModifier = {0}", GameContext.Current.GameOptions.KlingonModifier);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0970: GameOptions:CardassianModifier = {0}", GameContext.Current.GameOptions.CardassianModifier);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0973: GameOptions:DominionModifier = {0}", GameContext.Current.GameOptions.DominionModifier);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0976: GameOptions:BorgModifier = {0}", GameContext.Current.GameOptions.BorgModifier);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0980: GameOptions:TerranEmpireModifier = {0}", GameContext.Current.GameOptions.TerranEmpireModifier);

            GameLog.Core.GeneralDetails.DebugFormat("Step_0983: GameOptions:EmpireModifierRecurringBalancing = {0}", GameContext.Current.GameOptions.EmpireModifierRecurringBalancing);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0986: GameOptions:GamePace = {0}", GameContext.Current.GameOptions.GamePace);
            GameLog.Core.GeneralDetails.DebugFormat("Step_0990: GameOptions:TurnTimer = {0}", GameContext.Current.GameOptions.TurnTimerEnum);

            Table ToolTipImageSizeTable = GameContext.Current.GameTables.UniverseTables["Sizes"];
            //AAASpecialWidth1 = (int)Number.ParseSingle(ToolTipImageSizeTable["Width"][0]);
            //AAASpecialHeight1 = (int)Number.ParseSingle(ToolTipImageSizeTable["Height"][0]);
            //string _text = "AAASpecialWidth1=" + AAASpecialWidth1 + " x " + "AAASpecialHeight1=" + AAASpecialHeight1;
            //if (_writeDirectly) Console.WriteLine(_text);
            //GameLog.Core.GeneralDetails.DebugFormat(_text);

            Table BuyModTable = GameContext.Current.GameTables.GameOptionTables["BuyModifier"];
            int _buyMod = (int)Number.ParseSingle(BuyModTable["BuyMod"][0]);
            Table TaxModTable = GameContext.Current.GameTables.GameOptionTables["TaxModifier"];
            int _taxMod = (int)Number.ParseSingle(TaxModTable["TaxMod"][0]);
            // 3rd one is Maintenance, but no change for this at the moment




            /* With StrengthModifier it is possible to increase some stuff or to decrease */
            /* default value is 1.0 - range shall be 0.1 to 1.9 */
            /* all modifier are working in generell, not race-speficic */
            Table strengthTable = GameContext.Current.GameTables.GameOptionTables["StrengthModifier"];
            float EspionageMod = Number.ParseSingle(strengthTable["EspionageMod"][0]);
            float SabotageMod = Number.ParseSingle(strengthTable["SabotageMod"][0]);
            float InternalSecurityMod = Number.ParseSingle(strengthTable["InternalSecurityMod"][0]);
            float ShipProductionMod = Number.ParseSingle(strengthTable["ShipProductionMod"][0]);
            float ScienceSpeedMod = Number.ParseSingle(strengthTable["ScienceSpeedMod"][0]);
            float MinorPowerMod = Number.ParseSingle(strengthTable["MinorPowerMod"][0]);
            float MiningMod = Number.ParseSingle(strengthTable["MiningMod"][0]);
            float CreditsMod = Number.ParseSingle(strengthTable["CreditsMod"][0]);
            float DiplomacyTrustMod = Number.ParseSingle(strengthTable["DiplomacyTrustMod"][0]);
            float DiplomacyRegardMod = Number.ParseSingle(strengthTable["DiplomacyRegardMod"][0]);
            float FoodProductionMod = Number.ParseSingle(strengthTable["FoodProductionMod"][0]);
            float RaidingMod = Number.ParseSingle(strengthTable["RaidingMod"][0]);
            float ShipVisibilityMod = Number.ParseSingle(strengthTable["ShipVisibilityMod"][0]);
            float StationsStrenghtMod = Number.ParseSingle(strengthTable["StationsStrenghtMod"][0]);
            float OrbitalBatteryStrenghtMod = Number.ParseSingle(strengthTable["OrbitalBatteryStrenghtMod"][0]);
            float TroopTransportStrenghtMod = Number.ParseSingle(strengthTable["TroopTransportStrenghtMod"][0]);
            float ColonyTroopStrenghtMod = Number.ParseSingle(strengthTable["ColonyTroopStrenghtMod"][0]);

            //string _newline = _newline;

            _text = "Step_0995:; StrengthModifier: (might be not used)"
                //+ _newline +
                //+ EspionageMod + " for EspionageMod" + _newline
                //+ SabotageMod + " for SabotageMod" + _newline
                //+ InternalSecurityMod + " for InternalSecurityMod" + _newline
                //+ ShipProductionMod + " for ShipProductionMod" + _newline
                //+ ScienceSpeedMod + " for ScienceSpeedMod" + _newline
                //+ MinorPowerMod + " for MinorPowerMod" + _newline
                //+ MiningMod + " for MiningMod" + _newline
                //+ CreditsMod + " for CreditsMod" + _newline
                //+ DiplomacyTrustMod + " for DiplomacyTrustMod" + _newline
                //+ DiplomacyRegardMod + " for DiplomacyRegardMod" + _newline
                //+ FoodProductionMod + " for FoodProductionMod" + _newline
                //+ RaidingMod + " for RaidingMod" + _newline
                //+ ShipVisibilityMod + " for ShipVisibilityMod" + _newline
                //+ StationsStrenghtMod + " for StationsStrenghtMod" + _newline
                //+ OrbitalBatteryStrenghtMod + " for OrbitalBatteryStrenghtMod" + _newline
                //+ TroopTransportStrenghtMod + " for TroopTransportStrenghtMod" + _newline
                //+ ColonyTroopStrenghtMod + " for ColonyTroopStrenghtMod" + _newline
                ;

            if (_writeDirectly) Console.WriteLine(_text);
            //GameLog.Core.GameInitDataDetails.DebugFormat(_text);

            //doesn't work'
            //_text = "Step_0997: Window-Size" + (Frame).w + " x " + System.Windows.Window.Size + ", Normal or Maximized? =" + Window.WindowStateProperty;
            //if (_writeDirectly) Console.WriteLine(_text);
            //GameLog.Core.General.DebugFormat(_text);

            _game.TurnNumber = 1;
            //_tn = 1;

        }
        #endregion

        #region DoFleetMovement() Method
        private void Do_12_FleetHandling(GameContext _game)
        {
            //#pragma warning disable IDE0059 // Unnecessary assignment of a value
            //int turnnumber = _game.TurnNumber;  // Dummy, do not remove
            //                                   //#pragma warning restore IDE0059 // Unnecessary assignment of a value
            List<Fleet> _allFleets = GameContext.Current.Universe.Find<Fleet>().ToList();

            int _fuel_needed;
            string _newline = Environment.NewLine;
            string _text = "";
            string _text2 = "";
            bool _writeDirectly = true;


            _text = "Step_6001:; _allFleets.Count = " + _allFleets.Count;
            if (_writeDirectly) Console.WriteLine(_text);
            string _allFleets_report = _text + _newline;

            //GameLog.Core.GalaxyGeneratorDetails.DebugFormat(_text);

            foreach (var _civ in GameContext.Current.Civilizations)
            {
                CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ];
                List<Fleet> strandedFleets = GameContext.Current.Universe.FindOwned<Fleet>(_civ).Where(o => o.IsStranded).ToList();

                List<Sector> sectorList = new List<Sector>();

                sectorList = UnitAI.FindStrandedShipSectors(_civ);

                bool _strandedShipsSectorStillRelevant = false;
                _civM.DestroyOfShipOrdered = false;

                Sector _tmpStrandedShipsSector = _civM.HomeSystem.Sector;

                foreach (var _fleet in strandedFleets)
                {
                    //UnitAI.CreateUpdateFleetText(_fleet, out string _fleetText);
                    _text = _fleet.Location
                        //+ "   " + _fleet.ObjectID
                        + " > " + _fleet.Name
                        + " ( " + _fleet.Ships[0].DesignName + " )"
                    //+ " > " + _fleet.des
                    //GameEngine.LocationString(_fleet.Location.ToString())
                    //    + " > " +
                    //UnitAI.CreateUpdateFleetText(_fleet, out string _fleetText)
                    + " is stranded there..."

                        ;
                    _civM.SitRepEntries.Add(new ReportEntry_CoS(_civ, _fleet.Location, _text, "", "", SitRepPriority.Yellow));

                    if (_civM.StrandedShipsSector.Location.ToString() == _fleet.Sector.Location.ToString())
                    {
                        _strandedShipsSectorStillRelevant = true;
                    }


                }

                if (_strandedShipsSectorStillRelevant == false && _tmpStrandedShipsSector != null)
                {
                    _civM.StrandedShipsSector = _tmpStrandedShipsSector;

                    //_text =
                    //        _civM.StrandedShipsSector.Location
                    //        + " > = new StrandedShipsSector"

                    //            ;
                    //_civM.SitRepEntries.Add(new ReportEntry_CoS(_civ, _civM.StrandedShipsSector.Location, _text, "", "", SitRepPriority.Yellow));


                }
            }



            foreach (Fleet _fleet in _allFleets)
            {

                int shipNum = _fleet.Ships.Count();
                //GameEngine.LocationString(_colony.Location.ToString()) = GameEngine.LocationString(_fleet.Location.ToString());

                CivilizationManager _civM = GameContext.Current.CivilizationManagers[_fleet.Owner];


                string _singleShipDesign;
                if (shipNum == 1)
                    _singleShipDesign = _fleet.Ships[0].ShipDesign.ToString();
                else
                    _singleShipDesign = _fleet.Ships.Count() + " ships ";

                string _fleetAim = "None";
                string _fleetRouteSteps = "0";

                if (_fleet.Route != null && !_fleet.Route.IsEmpty)
                {
                    _fleetAim = _fleet.Route.Steps.Last().ToString();
                    _fleetRouteSteps = _fleet.Route.Steps.Count.ToString();

                    if (_fleetRouteSteps == "0")
                    {
                        _text =
                            "Step_6090:; Fleet " + _fleet.ObjectID
                            + " will arrive it's aim soon";
                        ;
                        //if (_writeDirectly) Console.WriteLine(_text);
                        _allFleets_report += _text + _newline;
                        _fleet.Activity = UnitActivity.Hold;
                    }
                }




                _text = "Step_6002:; "
                    + "Turn " + GameContext.Current.TurnNumber
                    + " > " /*+ _fleet.Owner.Name*/
                    /*+ " "*/ + _singleShipDesign
                    + " > " /*+ _fleet.ObjectID*/
                    /*+ " "*/ + _fleet.Name

                    + " at " + _fleet.Location

                    + ", Type " + _fleet.AITypeUnit
                    + ", " + _fleet.Activity
                    //+ " since Turn " + _fleet.ActivityStart
                    //+ ", Duration = " + _fleet.ActivityDuration
                    + ", AIM > " + _fleetAim
                    + ", OLD Order > " + _fleet.Order.OrderName
                    + ", RouteSteps = " + _fleetRouteSteps

                    ;
                //if (_writeDirectly) Console.WriteLine(_text);
                _allFleets_report += _text + _newline;
                //GameLog.Core.GalaxyGeneratorDetails.DebugFormat(_text);

                // works - _output for each single ship
                //if (_fleet.Route.Steps.Count() > 0 && shipNum > 1)
                //{
                //    for (int i = 0; i < shipNum; i++)
                //    {
                //        _text = "Step_6003:; Turn " + _game.TurnNumber + " >>> "
                //            + _fleet.Location;// + " > # Ship " + i /*+ " of Fleet"*/;

                //        Ship ship = _fleet.Ships[i];
                //        _text += ", Waypoints= " + _fleet.Route.Waypoints.Count + ", Steps= " + _fleet.Route.Steps.Count;
                //        _text += ", Order= " + _fleet.Order; //+ ", Steps= " + _fleet.Route.Steps.Count
                //        _text += " for Ship # "+ i + " = "  + ship.ObjectID + " " + ship.Name + " - " + ship.Design.Key;



                //        if (_writeDirectly) Console.WriteLine(_text);
                //        _allFleets_report += _text + _newline;
                //        //GameLog.Core.AIDetails.DebugFormat(_text);
                //    }
                //}


                // doubled info
                //if (_fleet.Activity == UnitActivity.Mission)
                //{
                //    _text =
                //        "Step_6094: Fleet " + _fleet.ObjectID
                //        + " > Activity = " + _fleet.Activity
                //        + " > AITypeUnit = " + _fleet.AITypeUnit
                //    ;
                //    if (_writeDirectly) Console.WriteLine(_text);
                //}

                //if (_fleet.AITypeUnit == AITypeUnit.Reserve)
                //{
                //    GameLog.Client.AIDetails.DebugFormat("*** Turn {0}: Reserve,  Owner = {1} Fleet location ={2}, AITypeUnit ={3}, UnitActivity ={4} Actibvity Duration ={5} Activity Start ={6}",
                //        turnnumber, _fleet.Owner.Name, _fleet.Location, _fleet.AITypeUnit, _fleet.Activity, _fleet.ActivityDuration, _fleet.ActivityStart);
                //}


                if (_fleet.Route.Steps.Count() > 0 && shipNum > 1)
                {
                    //GameLog.Client.AIDetails.DebugFormat("Step_6002: # {0} ships inside _fleet, {1} Waypoints to go, first step = {2}", shipNum, _fleet.Route.Waypoints.Count, _fleet.Route.Steps[0]);
                    for (int i = 0; i < shipNum; i++)
                    {
                        _text = "Step_6005:; # doubled # Fleet# Ship " + i;
                        Ship ship = _fleet.Ships[i];
                        _text += " = " + ship.ObjectID + " " + ship.Name + " - " + ship.Design.Key;
                        //if (_writeDirectly) Console.WriteLine(_text);
                        //GameLog.Core.AIDetails.DebugFormat(_text);
                    }
                }

                //If the _fleet is stranded and out of fuel range, it can't move
                if (_fleet.IsStranded && !_fleet.IsFleetInFuelRange())
                {
                    if (_fleet.IsRouteLocked)
                    {
                        _fleet.UnlockRoute();
                    }

                    _fleet.SetRoute(TravelRoute.Empty);

                    if (_fleet.Owner.IsHuman)
                    {
                        //Debugger.Break();
                    }

                    if (_civM.StrandedShipsSector.Location.ToString() == _civM.HomeSystem.Sector.Location.ToString()
                        && _civM.StrandedShipsSector.Location.ToString() != _fleet.Sector.Location.ToString())
                    {
                        _civM.StrandedShipsSector = _fleet.Sector;
                        _text = GameEngine.LocationString(_fleet.Location.ToString())
                            + " > a stranded ship was reported"  // that's a cheat > only StrandedShipsSector is reported, not every sector/ship
                            ;
                        _civM.SitRepEntries.Add(new ReportEntry_CoS(_fleet.Owner, _fleet.Location, _text, "", "", SitRepPriority.Pink));
                    }

                    //if (_fleet.HasConstructionShip)
                    //{
                    //    _fleet.Order = FleetOrders_All.BuildStationOrder;
                    //}
                }

                //if (_fleet.AITypeUnit != AITypeUnit.SystemDefense) // && _fleet.AITypeUnit == AITypeUnit.Attack)
                //{
                //    //GameLog.Client.AIDetails.DebugFormat("*** Turn {0}: {2} {1} >5 and Not SystemDefence, Unit: AIType={3}, Activity={4}, Duration={5}, Start ={6}",
                //    //    GameContext.Current.TurnNumber, _fleet.Owner.Name, _fleet.Location, _fleet.AITypeUnit, _fleet.Activity, _fleet.ActivityDuration, _fleet.ActivityStart);

                //    _fleet.Activity = UnitActivity.Mission;
                //    //_fleet.AITypeUnit = AITypeUnit.Explorer;
                //}




                //int _fuel_needed;
                int _fuel_range = _civM.MapData.GetFuelRange(_fleet.Location);
                int _deuterium_used = 0;

                /*
                 * If the _fleet is within fueling range, then try to top off the reserves of
                 * each ship in the _fleet.  We do this now in case a ship is out of fuel, but
                 * is now within fueling range, thus ensuring the ship will be able to move.
                 */
                if (!_fleet.IsInTow && (_fleet.Range >= _fuel_range))
                {
                    foreach (Ship ship in _fleet.Ships)
                    {
                        _fuel_needed = ship.FuelReserve.Maximum - ship.FuelReserve.CurrentValue;

                        if (_fuel_needed > 0)
                        {
                            _ = ship.FuelReserve.AdjustCurrent(
                                _civM.Resources[ResourceType.Deuterium].AdjustCurrent(-_fuel_needed));
                            _deuterium_used += _fuel_needed;
                            // Deuterium is for fuel into ships
                            _text = "Step_6006:; " + LocationString(ship.Location.ToString())
                                + " > Deuterium filled in: " + _fuel_needed

                                + " ;for; " + ship.ObjectID
                                + " ; " + ship.Name
                                + " ;for; " + ship.Design

                                ;
                            if (_writeDirectly)
                                Console.WriteLine(_text);
                        }
                    }
                }

                //Move the ships along their route
                for (int i = 0; i < _fleet.Speed; i++)
                {
                    if (_fleet.MoveAlongRoute())
                    {
                        _fleet.AdjustCrewExperience(5);
                    }
                    else
                    {
                        if (i == 0)
                        {
                            _fleet.AdjustCrewExperience(1);
                        }

                        _fuel_needed = _fleet.Ships.Count;
                        _deuterium_used += _fuel_needed;

                        _ = _civM.Resources[ResourceType.Deuterium].AdjustCurrent(_fuel_needed);
                        _civM.Resources[ResourceType.Deuterium].UpdateAndReset();
                        // Deuterium is for fuel into ships
                        //_text = "Fleet: Deuterium filled in: " + _fuel_needed

                        //    + ";for;" + _fleet.ObjectID
                        //    + "; " + _fleet.Name
                        //    + ";for;" + _fleet.Ships.Count

                        //    ;
                        //if (_writeDirectly) Console.WriteLine(_text);
                    }


                    //Destroy ships due to financial problems
                    if (_civM.DestroyOfShipOrdered == false && GameContext.Current.TurnNumber > 9)
                    {
                        if (_civM.MaintenanceCostLastTurn > _civM.TaxIncome * 5
                        || _civM.Credits.CurrentValue + 1000 < (100 * _civM.AverageTechLevel))
                        {
                            if (_fleet.Owner.Key == "BORG") { continue; }

                            Ship ship = _fleet.Ships[0];

                            _civM.DestroyOfShipOrdered = true;

                            string _objectIDText = ship.ObjectID.ToString() + " "; if (_objectIDText == "-1") _objectIDText = "";


                            _text2 = /*_objectIDText + blank*/ "* "
                                + ship.ObjectID + " " + ship.Name + "* ( " + ship.ShipType + " ) ";
                            // {0} > Ship {1} was destroyed for keeping credit costs low.
                            _text = string.Format(ResourceManager.GetString("SITREP_SHIP_DESTROYED_DUE_TO_LOW_CREDITS"), GameEngine.LocationString(_fleet.Location.ToString()), _text2);
                            //_text = "Empty? " + _text;
                            Console.WriteLine("Step_4118:; Turn " + GameContext.Current.TurnNumber + " " + _text);
                            //GameLog.Client.ShipsDetails.DebugFormat("shipDestroyed {0} Ship(s) went down a Black hole {1} {2}", shipsDestroyed, _fleet.Owner.Key, _fleet.Location);

                            _civM.SitRepEntries.Add(new ReportEntry_CoS(_fleet.Owner, _fleet.Location, _text, "", "", SitRepPriority.RedYellow));

                            ship.Destroy();
                        }
                        //checked for maintenance cost especially for destroyed ships
                        //        destroy just one ship per turnnumber

                        //break;
                    }


                    _fuel_range = _civM.MapData.GetFuelRange(_fleet.Location);

                    foreach (Ship ship in _fleet.Ships)
                    {
                        /*
                         * For each ship in the _fleet, deplete the fuel reserves by a 1 unit
                         * of Deuterium.  Then, if the _fleet is within fueling range, attempt
                         * to replenish that unit from the global stockpile.
                         */
                        _fuel_needed = ship.FuelReserve.AdjustCurrent(-1);  // old: 1 

                        //testing deuterium

                        if (_fleet.Range >= _fuel_range)
                        {
                            _ = ship.FuelReserve.AdjustCurrent(
                                _civM.Resources[ResourceType.Deuterium].AdjustCurrent(-_fuel_needed));
                            ship.FuelReserve.UpdateAndReset();

                            //_text = "Step_3037:; _civM_1 Deuterium CurrentValue= "
                            //    + _civM_1.Resources[ResourceType.Deuterium].CurrentValue
                            //    + " for " + _civM_1.Civilization.Key
                            //    ;
                            //if (boolCheckDeuterium)
                            //    if (_writeDirectly) Console.WriteLine(_text);
                            //GameLog.Client.General.InfoFormat(_text);
                        }

                    }
                    _civM.Resources[ResourceType.Deuterium].UpdateAndReset();

                    //bool boolCheckDeuterium = true;
                    //if (boolCheckDeuterium)
                    //{
                    //_text = "Deuterium CurrentValue= "
                    //    + _civM.Resources[ResourceType.Deuterium].CurrentValue
                    //    //+ ", " 
                    //    + ", _deuterium_used this turn= "+ _deuterium_used
                    //    ;

                    //if (_writeDirectly) Console.WriteLine("Step_3038:; " + _text);
                    //_civM.SitRepEntries.Add(new ReportEntry_CoS(_fleet.Owner, _fleet.Location, _text, _text, "", SitRepPriority.Pink));
                    //GameLog.Client.General.InfoFormat(_text);
                    //}

                }

                string _used_by = //_fleet.ObjectID
                    /*+" " +*/ _fleet.Location

                    + " > " + _fleet.Ships[0].Design
                    + " > " + _fleet.Name
                    ;
                if (_deuterium_used > 0)
                {
                    Report_Deuterium_used(_civM, _deuterium_used, _used_by);
                    _civM.Deuterium_Consume += _deuterium_used;
                }

                //_text = "Deuterium CurrentValue= "
                //    + _civM.Resources[ResourceType.Deuterium].CurrentValue
                //    + ", _deuterium_used this turn= " + _deuterium_used
                //    ;

                //if (_writeDirectly) Console.WriteLine("Step_3038:; " + _text);
                //_civM.SitRepEntries.Add(new ReportEntry_CoS(_fleet.Owner, _fleet.Location, _text, _text, "", SitRepPriority.Deuterium));

                // Blackhole
                if (_fleet.Sector.System != null && (_fleet.Sector.System.StarType == StarType.BlackHole))
                {
                    int shipsDamaged = 0;
                    int shipsDestroyed = 0;

                    if (_fleet.Ships != null) // Update FixBlackholeCrash (hopefully) 2 March 2019
                    {

                        foreach (Ship ship in _fleet.Ships)
                        {
                            int damage = RandomHelper.Roll(ship.HullStrength.CurrentValue);
                            if (damage >= ship.HullStrength.CurrentValue)
                            {
                                _text = _fleet.Location
                                    + " > Ship " + ship.ObjectID
                                    + " * " + ship.Name
                                    + " * ( " + ship.DesignName
                                    + " ) got destroyed by a Black Hole"
                                    ;
                                Console.WriteLine(_text);
                                _civM.SitRepEntries.Add(new ReportEntry_CoS(_fleet.Owner, _fleet.Location, _text, _text, "", SitRepPriority.RedYellow));
                                shipsDestroyed++;
                                ship.Destroy();

                            }
                            else
                            {
                                shipsDamaged++;
                                _ = ship.HullStrength.AdjustCurrent(-damage);

                                _text = _fleet.Location
                                        + " > Ship " + ship.ObjectID
                                        + " * " + ship.Name
                                        + " * ( " + ship.DesignName
                                        + " ) > got damaged by a Black Hole"
                                        + " > Hull at " + ship.HullStrength.CurrentValue + "%"
                                        ;
                                Console.WriteLine(_text);
                                _civM.SitRepEntries.Add(new ReportEntry_CoS(_fleet.Owner, _fleet.Location, _text, _text, "", SitRepPriority.Yellow));


                            }

                            if (_fleet.Ships != null) // 2nd try to fix blackhole 3 march 2019
                            {
                                break;
                            }
                        }

                    }


                    if ((shipsDamaged > 0) || (shipsDestroyed > 0))
                    {
                        _text = string.Format(ResourceManager.GetString("SITREP_BLACK_HOLE_ENCOUNTER"), _fleet.Location, shipsDestroyed, shipsDamaged);

                        //GameLog.Client.ShipsDetails.DebugFormat("shipDestroyed {0} Ship(s) went down a Black hole {1} {2}", shipsDestroyed, _fleet.Owner.Key, _fleet.Location);
                        //if (_writeDirectly) Console.WriteLine(_text);
                        _civM.SitRepEntries.Add(new ReportEntry_CoS(_fleet.Owner, _fleet.Location, _text, _text, "", SitRepPriority.Blue));
                    }
                } // End of Black Hole

                //if (_fleet.Route != null && _fleet.Location == _fleet.Route.Waypoints[_fleet.Route.Length])

                if (_fleet.Owner.IsHuman && _fleet.Route != null && _fleetAim != "None" && _fleet.Route.Length < 1)
                {
                    _text = GameEngine.LocationString(_fleet.Location.ToString())
                        + " > " + _fleet.Ships[0].Design
                        + " > "
                        //+ _fleet.ObjectID
                        //+ ":  " 
                        + _fleet.Name
                        + " > aim location is reached - please check for further orders"
                        //+ " ( old order = " + _fleet.Order + " ) "
                        ;
                    //FleetOrder _oldOrder = _fleet.Order;
                    _fleet.Order = FleetOrders_All.IdleOrder;

                    //GameLog.Client.ShipsDetails.DebugFormat("shipDestroyed {0} Ship(s) went down a Black hole {1} {2}", shipsDestroyed, _fleet.Owner.Key, _fleet.Location);

                    _civM.SitRepEntries.Add(new ReportEntry_CoS(_fleet.Owner, _fleet.Location, _text, _text, "", SitRepPriority.Green));
                    //Console.WriteLine("Step_6007:; Turn " + turnnumber + " > " + _text);
                }

            }
            _allFleets_report += _text + _newline;
            Console.WriteLine(Environment.NewLine + "Step_6016:; ## _allFleets_report " + _newline + _allFleets_report + "End of _allFleets_report, Count = " + _allFleets.Count + _newline);

            // please do not include into the next
            foreach (Fleet _fleet in _allFleets)
            {
                _fleet.Order?.OnTurnBeginning();

                SitReps_for_Fleets(_fleet);


            }

            HashSet<Station> _allStations = GameContext.Current.Universe.Find<Station>(UniverseObjectType.Station);
            foreach (Station _station in _allStations)
            {
                CivilizationManager _civM = GameContext.Current.CivilizationManagers[_station.OwnerID];

                _text = GameEngine.LocationString(_station.Location.ToString()) + " > Station " + _station.ObjectID
                    + ": " + _station.Design
                    + " ___ - Maint. " + _station.Design.MaintenanceCost
                    + " > * " /*+ _station.ObjectID + " " */+ _station.Name
                    + " *"  /*( Maint." + _station.Design.MaintenanceCost + " )"*/
                    + " > since Turn " + _station.TurnCreated /*+ " )"*/
                    + " > Shields: " + _station.ShieldStrength /*+ " )"*/
                    + " > Hull: " + _station.HullStrength /*+ " )"*/
                    ;
                Console.WriteLine("Step_3482:; " + _text);
                //GameLog.Core.CombatDetails.DebugFormat("Step_3282: " + _text);

                _civM.SitRepEntries.Add(new ReportEntry_CoS(_civM.Civilization, _station.Location, _text, "", ""
                    , SitRepPriority.Gray));
            }
            _text = "End of Do_12_FleetHandling";
        }

        private void Report_Deuterium_used(CivilizationManager _civM, int _deuterium_used, string _used_by)
        {
            string _text = "Resources > Deuterium currentValue= "
                            + _civM.Resources[ResourceType.Deuterium].CurrentValue
                            + ", _deuterium_used this turn= " + _deuterium_used
                            + " > by " + _used_by
                            ;

            //if (_writeDirectly) 
            Console.WriteLine("Step_3038:; " + _text);
            _civM.SitRepEntries.Add(new ReportEntry_CoS(_civM.Civilization, _civM.HomeSystem.Location
                , _text, _text, "", SitRepPriority.Deuterium));
        }
        #endregion

        #region DoDiplomacy() Method
        private void Do_13_Diplomacy()
        {
            DiplomacyHelper.Diplomacy_0_DoDiplomacy();
        } // End of Do_13_Diplo
        #endregion
        //string _text = "";
        //string _sender_civ = "";
        //string _recipient_civ = "";


        //// FIRST: Pending Actions
        //foreach (Civilization _civ1 in GameContext.Current.Civilizations)
        //{
        //    _text = "Step_1351:; Do_13_Diplomacy for > " + _civ1;
        //    string _newline = Environment.NewLine;
        //    //Console.WriteLine(_text);

        //    CivilizationManager _civM_1 = GameContext.Current.CivilizationManagers[_civ1];
        //    //Report_SomeSectors(_civ1, _civM_1); // moved

        //    string _diploStatusText = "";
        //    _diploStatusText += " " + _diploStatusText; // dummy - please keep



        //    Diplomat _diplomatCiv1 = Diplomat.Get(_civ1);
        //    _civM_1.Assault_Value_Defense_and_Distance = 999993;

        //    if (!_civ1.IsHuman)
        //    {
        //        DiplomacyHelper.AcceptingRejecting(_civ1);
        //    }

        //    DiplomacyHelper.Diplomacy_1_Basics(_civ1, _civM_1);  // e.g. Status = NoContact, War etc...


        //    // Second: Schedule delivery of outbound messages  Including Statementreceived
        //    _text = "Step_3091:; NEXT: *Second* Outgoing";
        //    //if (_combatWriteDirectly)
        //    //    //Console.WriteLine(_text);
        //    //GameLog.Core.DiplomacyDetails.DebugFormat(_text);



        //    foreach (Civilization _civ2 in GameContext.Current.Civilizations)
        //    {
        //        if (_civ1 == _civ2) { continue; }

        //        ForeignPower _diplomat_civ2 = _diplomatCiv1.GetForeignPower(_civ2);
        //        CivilizationManager _civM_2 = GameContext.Current.CivilizationManagers[_civ2];

        //        if (_diplomat_civ2.StatementReceived == null
        //            && _diplomat_civ2.ProposalSent == null
        //            && _diplomat_civ2.StatementSent == null
        //            && _diplomat_civ2.ResponseSent == null
        //            )
        //        {
        //            continue;
        //        }

        //        string _civ_pair = _civ1.Key + "-" +_civ2.Key;

        //        // \r\n
        //        _text = "\r\nStep_3192:; " + DateTime.Now
        //            + " > Diplomacy now > "
        //            + _civ1
        //            + " vs "
        //            + _civ2
        //            //+ ()
        //            ;
        //        Console.WriteLine(_text);


        //        //Diplomacy_9_ConsoleWriteline(_civ1, _civ2);

        //        // 2026-08-01 look at Diplomacy_4_Statement_Received(Statement _statement_received)

        //        //if (_diplomat_civ2.StatementReceived != null)//  Second.1 = StatementReceived
        //        //{
        //        //    _sender_civ = _diplomat_civ2.ProposalSent.Sender.ToString();
        //        //    _recipient_civ = _diplomat_civ2.ProposalSent.Recipient.ToString();

        //        //    //if (_sender_civ == _civ1.Key)
        //        //    //{
        //        //    Diplomacy.DiplomacyHelper.Diplomacy_4_Statement_Received(_diplomat_civ2.StatementReceived); //, _civ_pair);
        //        //    //}
        //        //}


        //        if (_diplomat_civ2.ProposalSent != null)
        //        {
        //            Diplomacy.DiplomacyHelper.Diplomacy_5_Proposal_Sent(_diplomat_civ2.ProposalSent);//  Second.2 = proposalSent
        //            //_sender_civ = _diplomat_civ2.ProposalSent.Sender.ToString();
        //            //_recipient_civ = _diplomat_civ2.ProposalSent.Recipient.ToString();

        //            //_text = "Step_7555:; "
        //            //    + DateTime.Now
        //            //    + " > _sender_civ= " + _sender_civ
        //            //    + " > " 
        //            //    + ", _civ1.LongName= " + _civ1.LongName
        //            //    + " > must be identical !!" 

        //            //    ;
        //            //Console.WriteLine(_text);


        //            //if (_sender_civ == _civ1.LongName)
        //            //{
        //            //Diplomacy.DiplomacyHelper.Diplomacy_5_Proposal_Sent(_diplomat_civ2.ProposalSent);//  Second.2 = proposalSent
        //            //}

        //        }

        //        if (_diplomat_civ2.StatementSent != null)
        //        {
        //            _sender_civ = _diplomat_civ2.StatementSent.Sender.ToString();
        //            _recipient_civ = _diplomat_civ2.StatementSent.Recipient.ToString();

        //            //if (_sender_civ == _civ1.Key)
        //            //{
        //            Diplomacy.DiplomacyHelper.Diplomacy_6_Statement_Sent(_diplomat_civ2.StatementSent);//  Second.3 = statementSent
        //            //}
        //        }

        //        if (_diplomat_civ2.ResponseSent != null)
        //        {
        //            _sender_civ = _diplomat_civ2.ResponseSent.Sender.ToString();
        //            _recipient_civ = _diplomat_civ2.ResponseSent.Recipient.ToString();

        //            //if (_sender_civ == _civ1.Key)
        //            //{
        //            Diplomacy.DiplomacyHelper.Diplomacy_7_Response_Sent(_diplomat_civ2.ResponseSent);//  Second.4 = responseSent
        //            //}
        //        }
        //        //_civM_1.Assault_Target_CivList.Add(_civ2);
        //    }
        //    //}


        //    // Third: Fulfill agreement obligations
        //    foreach (IAgreement agreement in GameContext.Current.AgreementMatrix)
        //    {
        //        AgreementFulfillmentVisitor.Visit(agreement);
        //    }


        //    //_civM_1.Assault_Target_CivList.Add(_civ2);

        //    //if (_civM_1.Assault_A_TargetCiv == null)
        //    //{

        //    if (_civ1.IsHuman)
        //    {
        //        //Debugger.Break();
        //        goto For_Human_Players_no_AI_Assault_Locations;
        //    }

        //    Assault_Accumulate_Location_1_Handle(_civ1, _civM_1);

        //    //if (_civM_1.Assault_Location != null
        //    //    && _civM_1.Assault_Accumulate_Location_1.ToString() != "(0, 0)")
        //    //{
        //    //    Civilization _civ2 = GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv.CivID].Civilization;
        //    //    //_text += "SystemAssault Location 1 = " + _civM_1.Assault_Accumulate_Location_1 + ", ";
        //    //    _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1
        //    //        , "Assault_Location= " + _civM_1.Assault_Location, "", "", SitRepPriority.Purple));
        //    //    // no center on Target
        //    //    //_civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv.CivID].HomeSystem.Location
        //    //    //    , "SystemAssault TargetCiv = " + _civM_1.Assault_A_TargetCiv, "", "", SitRepPriority.Purple));

        //    //    //Diplomat _foreignPowerCiv2 = Diplomat.Get(_civ2);
        //    //    ForeignPower _foreignPowerCiv2 = _diplomatCiv1.GetForeignPower(_civ2);
        //    //    ForeignPowerStatus _foreignPowerStatus = _diplomatCiv1.GetForeignPower(_civ2).DiplomacyData.Status;

        //    //    if (_foreignPowerStatus != ForeignPowerStatus.AtWar)
        //    //    {

        //    //        // 
        //    //        CivilizationManager _civM_2 = GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv.CivID];
        //    //        UnitAI.GetBestSystemFor_AccumulateFor_SystemAttack(_civM_2.HomeSystem.Sector, _civM_1.HomeSystem.Sector, out Sector _sector);
        //    //        _civM_1.Assault_Accumulate_Sector_1 = _sector;

        //    //        string _systemAssaultSector_Text = "Assault_Accumulate_Sector_1 is set to Sector " + _sector.ToString();
        //    //        _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, _sector.Location, _systemAssaultSector_Text, "", "", SitRepPriority.Purple));

        //    //        string _systemAssaultLocation_Text = "Assault_Accumulate_Location_1 is set to Location " + _sector.Location.ToString();
        //    //        _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, _sector.Location, _systemAssaultLocation_Text, "", "", SitRepPriority.Purple));

        //    //        _text = "DefenseValueSector(_civM_2.HomeSystem.Sector.TradeRouteIndicator);";

        //    //        //int _defense = 10; // 
        //    //        _civM_1.Assault_DefenseValue = _civM_2.HomeSystem.Sector.GetDefenseValueSector();
        //    //        //_civM_2.HomeSystem.Sector.GetDefenseValueSector();
        //    //        // DefenseValue;//
        //    //        //GetDefenseValueSector(_civM_2.HomeSystem.Sector);

        //    //        //if (_civM_2.HomeSystem.Sector.Station != null)
        //    //        //{
        //    //        //    _defense += _civM_2.HomeSystem.Sector.Station.Fire_Power_Orbital / 200;  // _station only half
        //    //        //    _defense += _civM_2.HomeSystem.Colony.Population.CurrentValue;  // 
        //    //        //    if (_civM_2.HomeSystem.Colony.OrbitalBatteries.Count > 0)
        //    //        //    {
        //    //        //        _defense += _civM_2.HomeSystem.Colony.OrbitalBatteries.Count
        //    //        //                         * (_civM_2.HomeSystem.Colony.OrbitalBatteries[0].Design.PrimaryWeapon.Count
        //    //        //                         * _civM_2.HomeSystem.Colony.OrbitalBatteries[0].Design.PrimaryWeapon.Damage)
        //    //        //                         + (_civM_2.HomeSystem.Colony.OrbitalBatteries[0].Design.SecondaryWeapon.Count
        //    //        //                         * _civM_2.HomeSystem.Colony.OrbitalBatteries[0].Design.SecondaryWeapon.Damage)

        //    //        //                         ; 


        //    //        //    }
        //    //        //    _civM_1.Assault_DefenseValue = _defense;
        //    //        //}

        //    //    }


        //    //}
        //    //else
        //    //{
        //    //    if (_civM_1.Assault_A_TargetCiv != null)
        //    //    {
        //    //        string _targetCivtext = "Assault_A_TargetCiv is set to= " + _civM_1.Assault_A_TargetCiv.Name
        //    //            + " at " + _civM_1.HomeSystem.Location
        //    //            ;
        //    //        _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1, _targetCivtext, "", "", SitRepPriority.Gray));

        //    //        if (_civM_1.Assault_Accumulate_Sector_1 != null)
        //    //        {
        //    //            CivilizationManager _civM_temp = GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv];
        //    //            UnitAI.GetBestSystemFor_AccumulateFor_SystemAttack(_civM_temp.HomeSystem.Sector, _civM_1.HomeSystem.Sector, out Sector _sector);
        //    //            _civM_1.Assault_Accumulate_Sector_1 = _sector;
        //    //            string _systemAssaultSector_Text = "Assault_Accumulate_Sector_1 is set to Sector " + _sector.ToString();
        //    //            _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1, _systemAssaultSector_Text, "", "", SitRepPriority.Purple));

        //    //            string _systemAssaultLocation_Text = "Assault_Accumulate_Location_1 is set to Location " + _sector.Location.ToString();
        //    //            _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1, _systemAssaultLocation_Text, "", "", SitRepPriority.Purple));
        //    //        }
        //    //        else
        //    //        {

        //    //            string _noTargetCivtext = "Not set: Assault_Accumulate_Location_1";
        //    //            _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1, _noTargetCivtext, "", "", SitRepPriority.Gray));

        //    //        }
        //    //    }
        //    //} // end of else


        //    //if (_writeDirectly) Console.WriteLine("Step_7727:; _diplomacyBasicsSummary_Text="
        //    //    + _diplomacyBasicsSummary_Text + _newline
        //    //    + "End of _diplomacyBasicsSummary_Text" + _newline

        //    //    );

        //    //_diplomacyBasicsSummary_Text = "";

        //    if (_civM_1.Assault_A_TargetCiv != null)
        //    {
        //        _text = "Step_7729:; Assault_A_TargetCiv= " + _civM_1.Assault_A_TargetCiv.Name
        //                + " at " + _civM_1.HomeSystem.Location
        //                + " for " + _civM_1.Civilization.Key
        //                ;
        //        //if (_writeDirectly)
        //        Console.WriteLine(_text);
        //    }
        //For_Human_Players_no_AI_Assault_Locations:;


        //} // End of foreach _civ1
        //Report_Agreement_Matrix();
        //} // End of Do_13_Diplo
        //#endregion

        public static void Assault_Accumulate_Location_1_Handle(CivilizationManager _civM_1)
        {
            string _text;
            Civilization _civ1 = _civM_1.Civilization;

            if (_civM_1.Assault_Location != null
                && _civM_1.Assault_Accumulate_Location_1.ToString() != "(0, 0)")
            {
                Diplomat _diplomatCiv1 = Diplomat.Get(_civ1);
                Civilization _civ2 = GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv.CivID].Civilization;
                //_text += "SystemAssault Location 1 = " + _civM_1.Assault_Accumulate_Location_1 + ", ";

                //_civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1
                //    , "Assault_Location= " + _civM_1.Assault_Location, "", "", SitRepPriority.Purple));

                // no center on Target
                //_civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv.CivID].HomeSystem.Location
                //    , "SystemAssault TargetCiv = " + _civM_1.Assault_A_TargetCiv, "", "", SitRepPriority.Purple));

                //Diplomat _foreignPowerCiv2 = Diplomat.Get(_civ2);
                ForeignPower _foreignPowerCiv2 = _diplomatCiv1.GetForeignPower(_civ2);
                ForeignPowerStatus _foreignPowerStatus = _diplomatCiv1.GetForeignPower(_civ2).DiplomacyData.Status;

                if (_foreignPowerStatus != ForeignPowerStatus.AtWar)
                {

                    CivilizationManager _civM_2 = GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv.CivID];
                    UnitAI.GetBestSystemFor_AccumulateFor_SystemAttack(_civM_2.HomeSystem.Sector, _civM_1.HomeSystem.Sector, out Sector _sector);
                    _civM_1.Assault_Accumulate_Sector_1 = _sector;

                    string _systemAssaultSector_Text = "Assault_Accumulate_Sector_1 is set to Sector " + _sector.ToString();
                    _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, _sector.Location, _systemAssaultSector_Text, "", "", SitRepPriority.Gray));

                    string _systemAssaultLocation_Text = "Assault_Accumulate_Location_1 is set to Location " + _sector.Location.ToString();
                    _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, _sector.Location, _systemAssaultLocation_Text, "", "", SitRepPriority.Gray));

                    _text = "DefenseValueSector(_civM_2.HomeSystem.Sector.TradeRouteIndicator);";

                    //int _defense = 10; // 
                    _civM_1.Assault_DefenseValue = _civM_2.HomeSystem.Sector.GetDefenseValueSector();
                    //_civM_2.HomeSystem.Sector.GetDefenseValueSector();
                    // DefenseValue;//
                    //GetDefenseValueSector(_civM_2.HomeSystem.Sector);

                    //if (_civM_2.HomeSystem.Sector.Station != null)
                    //{
                    //    _defense += _civM_2.HomeSystem.Sector.Station.Fire_Power_Orbital / 200;  // _station only half
                    //    _defense += _civM_2.HomeSystem.Colony.Population.CurrentValue;  // 
                    //    if (_civM_2.HomeSystem.Colony.OrbitalBatteries.Count > 0)
                    //    {
                    //        _defense += _civM_2.HomeSystem.Colony.OrbitalBatteries.Count
                    //                         * (_civM_2.HomeSystem.Colony.OrbitalBatteries[0].Design.PrimaryWeapon.Count
                    //                         * _civM_2.HomeSystem.Colony.OrbitalBatteries[0].Design.PrimaryWeapon.Damage)
                    //                         + (_civM_2.HomeSystem.Colony.OrbitalBatteries[0].Design.SecondaryWeapon.Count
                    //                         * _civM_2.HomeSystem.Colony.OrbitalBatteries[0].Design.SecondaryWeapon.Damage)

                    //                         ; 


                    //    }
                    //    _civM_1.Assault_DefenseValue = _defense;
                    //}


                }


            }
            else
            {
                if (_civM_1.Assault_A_TargetCiv != null)
                {
                    string _targetCivtext = "Assault_A_TargetCiv is set to= " + _civM_1.Assault_A_TargetCiv.Name
                        + " at " + _civM_1.HomeSystem.Location
                        ;
                    _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1, _targetCivtext, "", "", SitRepPriority.Gray));

                    if (_civM_1.Assault_Accumulate_Sector_1 != null)
                    {
                        CivilizationManager _civM_temp = GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv];
                        UnitAI.GetBestSystemFor_AccumulateFor_SystemAttack(_civM_temp.HomeSystem.Sector, _civM_1.HomeSystem.Sector, out Sector _sector);
                        _civM_1.Assault_Accumulate_Sector_1 = _sector;
                        string _systemAssaultSector_Text = "Assault_Accumulate_Sector_1 is set to Sector " + _sector.ToString();
                        _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1, _systemAssaultSector_Text, "", "", SitRepPriority.Gray));

                        string _systemAssaultLocation_Text = "Assault_Accumulate_Location_1 is set to Location " + _sector.Location.ToString();
                        _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1, _systemAssaultLocation_Text, "", "", SitRepPriority.Gray));
                    }
                    else
                    {

                        string _noTargetCivtext = "Not set: Assault_Accumulate_Location_1";
                        _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1, _noTargetCivtext, "", "", SitRepPriority.Gray));

                    }
                }
            } // end of else
        }


        //private void Find_Assault_Targets(Civilization _civ1, CivilizationManager civM_1)
        //{

        //}

        private void CreateProposal_OpenBorders(Civilization counterparty, Civilization owner) //, object affiliation)
        {
            List<Clause> clauses = new List<Clause>();
            clauses.Add(new Clause(ClauseType.TreatyOpenBorders));



        }

        public int LocationFirePower(MapLocation _loc, out int _location_fire_power)
        {
            _location_fire_power = 10;


            Sector _sector = new Sector(_loc);

            IList<string> _involved_civs = new List<string>();
            //_involved_civs.Add("Dummy");


            // atm all fleets are counted for firepower, even own ones and not involved ones

            List<Fleet> _all_fleets_here = GameContext.Current.Universe.Find<Fleet>()//(_civ).ToList()
            .Where(a => a.Location.ToString() == _loc.ToString())
            .ToList()
            ;



            foreach (var item in _all_fleets_here)
            {
                _location_fire_power += item.Fire_power_fleet();

                if (!_involved_civs.Contains(item.Owner.ToString()))
                {
                    _involved_civs.Add(item.Owner.Key);
                }
            }

            if (_sector.Station != null)// && _sector.Station.OwnerID != this._civ)
            {
                _location_fire_power += _sector.Station.Fire_Power_Orbital;
            }

            if (_sector.System != null && _sector.System.Colony != null)// && _sector.Station.OwnerID != this._civ)
            {
                _location_fire_power += Colony.DefenseValue(_sector.System.Colony);


            }


            //var _ships_in_location = GetShipsAtLocation(_loc);
            return _location_fire_power;
        }

        private void Report_SomeSectors(Civilization _civ1, CivilizationManager _civM_1)
        {
            string _text;

            if (_civ1.IsEmpire)
            {
                _text = ResourceManager.GetString("DOUBLE_CLICK_FOR_GOING_THERE"); // for going there

                if (_civM_1.AccumulateLocation != null && _civM_1.AccumulateLocation.ToString() != "(0, 0)")
                {
                    //_text += "Accumulate Sector = " + _civM_1.AccumulateLocation + ", ";
                    _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, _civM_1.AccumulateLocation,
                        "Accumulate Sector = " + _civM_1.AccumulateLocation + _text, "", "", SitRepPriority.Purple));
                }



                if (_civM_1.Assault_Accumulate_Location_1 != null && _civM_1.Assault_Accumulate_Location_1.ToString() != "(0, 0)")
                {
                    _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, _civM_1.Assault_Location
                        , "Assault Location= " + _civM_1.Assault_Location, "", "", SitRepPriority.Purple));

                    //_text += "SystemAssault Location 1 = " + _civM_1.Assault_Accumulate_Location_1 + ", ";
                    _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, _civM_1.Assault_Accumulate_Location_1
                        , "Assault Accumulate Location 1 = " + _civM_1.Assault_Accumulate_Location_1 + _text, "", "", SitRepPriority.Purple));
                }

                //if (_civM_1.SystemAssault_Accumulate_Location_2 != null && _civM_1.SystemAssault_Accumulate_Location_2.ToString() != "(0, 0)")
                //{
                //    //_text += "SystemAssault Location 2 = " + _civM_1.SystemAssault_Accumulate_Location_2 + ", ";
                //    _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, _civM_1.SystemAssault_Accumulate_Location_2
                //        , "SystemAssault Accumulate Location 2 = " + _civM_1.SystemAssault_Accumulate_Location_2 + _text, "", "", SitRepPriority.Purple));
                //}

                if (_civM_1.StrandedShipsSector.Location != _civM_1.HomeSystem.Sector.Location && _civM_1.StrandedShipsSector != null && _civM_1.StrandedShipsSector.ToString() != "(0, 0)")
                {
                    //_text += "SystemAssault Location 2 = " + _civM_1.SystemAssault_Accumulate_Location_2 + ", ";
                    _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civ1, _civM_1.StrandedShipsSector.Location
                        , "StrandedShipsSector = " + _civM_1.StrandedShipsSector + _text, "", "", SitRepPriority.Purple));
                }

                //if (_text != "") // separated lines allow a double click and so a markup in the _map
                //{
                //    _civM_1.SitRepEntries.Add(new ReportEntry_NoAction(_civ1
                //    , _text, "", "", SitRepPriority.Purple));
                //}
            }
        }


        //private void DoBorgDiploApply(Civilization _civ1, Civilization _civ2)
        //{
        //    //Diplomat _diplomat1 = Diplomat.Get(_civ1);
        //    //ForeignPower _diplomatForeignPower_Civ2 = _diplomat1.GetForeignPower(_civ2);
        //    ////Borg                    
        //    //if (_civ1.CivID == 6 || _civ1.Key == "BORG")
        //    //{
        //    //    //var aForeignPower = _diplomat1.GetForeignPower(_civ2);
        //    //    DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);
        //    //    DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);

        //    //    //continue;
        //    //}
        //    //if (_civ2.CivID == 6 || _civ2.Key == "BORG")
        //    //{
        //    //    DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);
        //    //    DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);

        //    //    //continue;
        //    //}
        //    //_text = "Step_7720:; Do_13_Diplomacy > " + _civ1 + "; vs; " + _civ2 + "; > Borg involved";
        //    //if (_writeDirectly) Console.WriteLine(_text);
        //}



        private void DiplomacyDoStatus(Civilization _civ1, Civilization _civ2)
        {
            // empty > included into Do_13_Diplomacy()


            //    Diplomat _diplomat1 = Diplomat.Get(_civ1);
            //    CivilizationManager _civM_1 = GameContext.Current.CivilizationManagers[_civ1];
            //    //Diplomat _diplomat1 = Diplomat.Get(_civ1);

            //    ForeignPower _diplomatForeignPower_Civ2 = _diplomat1.GetForeignPower(_civ2);
            //    CivilizationManager _civM_2 = GameContext.Current.CivilizationManagers[_civ2];
            //    ForeignPowerStatus _foreignPowerStatus = _diplomat1.GetForeignPower(_civ2).DiplomacyData.Status;

            //    List<Civilization> _possibleTargetCivs = new List<Civilization>();

            //    string _diplomacyBasicsSummary_Text = "";

            //    //Debugger.Break()
            //    //if (_civ1.IsHuman && _foreignPowerStatus != ForeignPowerStatus.NoContact) { Debugger.Break(); }


            //    //AtWar
            //    if (_foreignPowerStatus == ForeignPowerStatus.AtWar)
            //    {


            //        DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);
            //        DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);
            //        _text = "Step_7732:; Do_13_Diplomacy > " + _civ1 + "; vs ; " + _civ2 + "; > AtWar";
            //        //if (_writeDirectly) Console.WriteLine(_text);

            //        //List<Civilization> _possibleTargetCivs = new List<Civilization>();

            //        //if (_civ1.IsHuman)
            //        //{
            //        //    Debugger.Break();
            //        //}

            //        //_civM_1.Assault_Target_CivList.AddRange(_civ2.);
            //        //_civM_1.Assault_Target_CivList.Distinct();
            //        _possibleTargetCivs.Add(_civ2);
            //        _possibleTargetCivs.Distinct();

            //    }
            //    List<Civilization> _target_help_list = new List<Civilization>() { _civ1 };
            //    //_target_help_list.Add(_civ1);
            //    if (GameContext.Current.CivilizationManagers[_civ1].Assault_Target_CivList == null
            //        || GameContext.Current.CivilizationManagers[_civ1].Assault_Target_CivList.Count == 0)
            //    {
            //        GameContext.Current.CivilizationManagers[_civ1].Assault_Target_CivList = _target_help_list;
            //    }
            //    else
            //    {
            //        GameContext.Current.CivilizationManagers[_civ1].Assault_Target_CivList.AddRange(_possibleTargetCivs);
            //        _target_help_list = GameContext.Current.CivilizationManagers[_civ1].Assault_Target_CivList;
            //        //_target_help_list = _target_help_list;
            //        GameContext.Current.CivilizationManagers[_civ1].Assault_Target_CivList = _target_help_list.Distinct().ToList();

            //        //Debugger.Break()
            //        //if (_civ1.IsHuman && _foreignPowerStatus != ForeignPowerStatus.NoContact) { Debugger.Break(); }

            //    }


            //    //if (_possibleTargetCivs.Count > 0)
            //    //{
            //    //    //GameContext.Current.CivilizationManagers[_civ1].Assault_Target_CivList = _possibleTargetCivs;
            //    //    GameContext.Current.CivilizationManagers[_civ1].Assault_Target_CivList.AddRange(_possibleTargetCivs);
            //    //}


            //    //GameContext.Current.CivilizationManagers[_civ1].TargetList_Update(_target_help_list);
            //    //GameContext.Current.CivilizationManagers[_civ1].TargetList_Update(_civ1);

            //    string _atWarText = "";

            //    if (_foreignPowerStatus == ForeignPowerStatus.AtWar
            //            && _civM_1.Assault_Target_CivList != null
            //            && _civM_1.Assault_Target_CivList.Count > 0)
            //    {

            //        _target_ColoniesLocations = new Dictionary<Civilization, int>();
            //        _target_ColoniesLocations.Add(_civ1, 99);


            //        foreach (var _item in _civM_1.Assault_Target_CivList)
            //        {
            //            MapLocation _loc_1 = _civM_1.HomeSystem.Location;
            //            MapLocation _loc_2 = GameContext.Current.CivilizationManagers[_item.CivID].HomeSystem.Location;
            //            int _distance = (int)Math.Sqrt((int)Math.Pow(_loc_1.X - _loc_2.X, 2)
            //                + (int)Math.Pow(_loc_1.Y - _loc_2.Y, 2));
            //            if (_loc_2 == _loc_1)
            //            {
            //                _distance += 50;
            //            }
            //            if (!_target_ColoniesLocations.ContainsKey(_item))
            //            {
            //                _target_ColoniesLocations.Add(_item, _distance);
            //            }
            //            //if (_civ1.IsHuman && _foreignPowerStatus != ForeignPowerStatus.NoContact) { Debugger.Break(); }
            //        }

            //        //Debugger.Break()
            //        //if (_civ1.IsHuman && _foreignPowerStatus != ForeignPowerStatus.NoContact) { Debugger.Break(); }

            //        //var _nearest_target = _target_ColoniesLocations.Aggregate((l, r) => l.Value < r.Value ? l : r).Key;

            //        //_civM_1.Assault_A_TargetCiv = _nearest_target;
            //        //_text = "Step_7737:; Do_13_Diplomacy > "
            //        //    + "AtWar > nearest Target: "
            //        //    + _civ1 + " at " + _civM_1.HomeSystem.Location + "; vs ; "
            //        //    + _civ2 + " at " + _civM_2.HomeSystem.Location
            //        //    //+ _civ2 + " at " + GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv].HomeSystem.Location
            //        //    + ", Distance= " + MapLocation.GetDistance(_civM_1.HomeSystem.Location, _civM_2.HomeSystem.Location)
            //        //    //+ ", Distance=" + MapLocation.GetDistance(_civM_1.HomeSystem.Location, GameContext.Current.CivilizationManagers[_civ2.CivID].HomeSystem.Location)

            //        //    ;
            //        //if (_writeDirectly) Console.WriteLine(_text);

            //        //if (_civ1.IsHuman) { Debugger.Break(); }



            //        int _minValue = 98;
            //        foreach (var _item in _target_ColoniesLocations)
            //        {
            //            if (_item.Value < _minValue)
            //            {
            //                _minValue = _item.Value;
            //                _civM_1.Assault_A_TargetCiv = _item.Key;

            //                _text = "Step_7736:; Do_13_Diplomacy > "
            //                            + "AtWar > nearest Target: "
            //                            + _civ1 + " at " + _civM_1.HomeSystem.Location + "; vs ; "
            //                            + _civ2 + " at " + _civM_2.HomeSystem.Location
            //                            //+ _civ2 + " at " + GameContext.Current.CivilizationManagers[_civM_1.Assault_A_TargetCiv].HomeSystem.Location
            //                            + ", Distance= " + MapLocation.GetDistance(_civM_1.HomeSystem.Location, _civM_2.HomeSystem.Location)
            //                            //+ ", Distance=" + MapLocation.GetDistance(_civM_1.HomeSystem.Location, GameContext.Current.CivilizationManagers[_civ2.CivID].HomeSystem.Location)

            //                            ;
            //                if (_writeDirectly) Console.WriteLine(_text);
            //                _diplomacyBasicsSummary_Text += _newline + _text;

            //                //if (_civ1.IsHuman) { Debugger.Break(); }

            //            }
            //        }

            //        _text = "Step_7737:; Do_13_Diplomacy > "

            //                + _civ1 + " at " + _civM_1.HomeSystem.Location /*+ "; vs ; "*/
            //                //+ " nearest Target: "
            //                + "; AtWar > Distance= " + MapLocation.GetDistance(_civM_1.HomeSystem.Location, _civM_2.HomeSystem.Location)
            //                + " for " + _civ2 + " at " + _civM_2.HomeSystem.Location
            //                ;
            //        //if (_writeDirectly) Console.WriteLine(_text);
            //        _atWarText = _text;



            //        if (_civ1.IsHuman) { Debugger.Break(); }

            //    }

            //        Console.WriteLine(_newline + "Step_7732:; Begin of _diplomacyBasicsSummary_Text" + /*_newline + */_diplomacyBasicsSummary_Text + _newline + "End of _diplomacyBasicsSummary_Text" + _newline);


            //    if (_civ1.IsHuman 
            //        && _foreignPowerStatus != ForeignPowerStatus.NoContact 
            //        && _foreignPowerStatus != ForeignPowerStatus.AtWar)
            //    {
            //        if (_atWarText == "") _atWarText = "Step_7738:; Do_13_Diplomacy > with nobody for " + _civ1;
            //        if (_writeDirectly) Console.WriteLine(_atWarText);
            //        //Debugger.Break();
            //    }


            //    //var _nearest_target = _target_ColoniesLocations.Aggregate((l, r) => l.Value < r.Value ? l : r).Key;
            //    //// doubled))
            //    //if (l.Value < r.Value)
            //    //{
            //    //    _civM_1.Assault_A_TargetCiv = _target_ColoniesLocations.Aggregate((l, r) => l).Key;
            //    //}
            //    //else
            //    //{
            //    //    _civM_1.Assault_A_TargetCiv = _target_ColoniesLocations.Aggregate((l, r) => r).Key;
            //    //}



            //    int _regard = _diplomatForeignPower_Civ2.DiplomacyData.Regard.CurrentValue;
            //    int _trust = _diplomatForeignPower_Civ2.DiplomacyData.Trust.CurrentValue;

            //    //_text = "Step_7742:; Do_13_Diplomacy > " + _civ1 + "; vs; " + _civ2 
            //    //    + "; > Regard =;" + _regard + "; > Trust =;" + _trust;
            //    //if (_writeDirectly) Console.WriteLine(_text);
            //    //////_text = "Step_7744:; Do_13_Diplomacy > " + _civ1 + "; vs; " + _civ2 + "; > Trust =;" + _trust;
            //    //////if (_writeDirectly) Console.WriteLine(_text);

            //    if (_foreignPowerStatus == ForeignPowerStatus.Affiliated)
            //    {
            //        //_text = "Step_7750:; Do_13_Diplomacy > " + _civ1 + "; vs; " + _civ2 + "; > Affiliated";
            //        //if (_writeDirectly) Console.WriteLine(_text);
            //        if (_regard < 850)
            //            DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 3); // 2 each turnnumber
            //        if (_trust < 800)
            //            DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 4);
            //        //_text = 
            //    }

            //    if (_foreignPowerStatus == ForeignPowerStatus.Allied)
            //    {
            //        //_text = "Step_7760:; Do_13_Diplomacy > " + _civ1 + "; vs; " + _civ2 + "; > Allied";
            //        //if (_writeDirectly) Console.WriteLine(_text);
            //        if (_regard < 850)
            //            DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 2); // 2 each turnnumber
            //        if (_trust < 800)
            //            DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 3);

            //    }

            //    if (_foreignPowerStatus == ForeignPowerStatus.Friendly)  // Open Borders
            //    {
            //        //_text = "Step_7770:; Do_13_Diplomacy > " + _civ1 + "; vs; " + _civ2 + "; > Friendly";
            //        //if (_writeDirectly) Console.WriteLine(_text);
            //        if (_regard < 650)
            //            DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 2); // 2 each turnnumber
            //        if (_trust < 600)
            //            DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 2);

            //    }


            //    if (_foreignPowerStatus == ForeignPowerStatus.Peace)
            //    {
            //        //_text = "Step_7780:; Do_13_Diplomacy > " + _civ1 + "; vs; " + _civ2 + "; > Peace";
            //        //if (_writeDirectly) Console.WriteLine(_text);
            //        //if (_regard < 850)
            //        //    DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 2); // 2 each turnnumber
            //        if (_trust < 600)
            //            DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 3);

            //    }

            //    if (_foreignPowerStatus == ForeignPowerStatus.Neutral)
            //    {
            //        //_text = "Step_7710:; Do_13_Diplomacy > " + _civ1 + "; vs; " + _civ2 + "; > Neutral";
            //        //if (_writeDirectly) Console.WriteLine(_text);
            //        if (_regard < 650)
            //            DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 2); // 2 each turnnumber
            //        if (_trust < 600)
            //            DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, 2);

            //    }

            //    //Borg                    
            //    //if (_itIsBorg == true)
            //    ////{
            //    //if (_civ1.CivID == 6 || _civ1.Key == "BORG")
            //    //{
            //    //    //var aForeignPower = _diplomat1.GetForeignPower(_civ2);
            //    //    DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);
            //    //    DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);

            //    //    continue;
            //    //}
            //    //if (_civ2.CivID == 6 || _civ2.Key == "BORG")
            //    //{
            //    //    DiplomacyHelper.Apply_TrustChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);
            //    //    DiplomacyHelper.ApplyRegardChange("",_diplomatForeignPower_Civ2.Counterparty, _diplomatForeignPower_Civ2.Owner, -1000);

            //    //    continue;
            //    //}
            //    //_text = "Step_7720:; Do_13_Diplomacy > " + _civ1 + "; vs; " + _civ2 + "; > Borg involved";
            //    ////if (_writeDirectly) Console.WriteLine(_text);
            //    ////continue;
            //    ////}
        }





        //#endregion

        #region DoCombat() Method
        void Do_15_Combat(GameContext _game)
        {
            string _text = "Step_8009:; ---- Do_15_Combat --------------------";
            Console.WriteLine(_text);

            HashSet<MapLocation> _combatLocations = new HashSet<MapLocation>();
            HashSet<MapLocation> _invasionLocations = new HashSet<MapLocation>();
            List<List<CombatAssets>> _combats = new List<List<CombatAssets>>();
            List<InvasionArena> _invasions = new List<InvasionArena>();
            List<Fleet> _fleetsAtLocation = new List<Fleet>(GameContext.Current.Universe.Find<Fleet>(UniverseObjectType.Fleet))
                //.Where(_f => _f.Location == _combatLocations || )
                .ToList();

            foreach (Fleet _fleet in _fleetsAtLocation)
            {
                if (!_combatLocations.Contains(_fleet.Location))
                {
                    List<CombatAssets> _assets = CombatHelper.GetCombatAssets(_fleet.Location); // part of altering collection while using from GameEngine 216 and CombatHelper.cs line 58
                    List<Civilization> _fleetsOwners = _fleetsAtLocation
                            .Select(o => o.Owner)
                            .Distinct()
                            .ToList();

                    if (_assets.Count > 1 && _fleetsOwners.Count > 1)
                    {
                        foreach (Fleet nextFleet in _fleetsAtLocation)
                        {
                            if (_fleet.Owner == nextFleet.Owner ||
                                CombatHelper.WillFightAlongside(_fleet.Owner, nextFleet.Owner) ||
                                !CombatHelper.WillEngage(_fleet.Owner, nextFleet.Owner))
                            {
                                continue;
                            }
                        }

                        _combats.Add(_assets); // we add all the ships at this location if there is any _combat. Combat decides who is in and on what side
                        _ = _combatLocations.Add(_fleet.Location);
                    }
                }

                if (!_invasionLocations.Contains(_fleet.Location))
                {
                    if (_fleet.Sector.System != null)
                    {
                        if (_fleet.Order is AssaultSystemOrder)
                        {
                            _invasions.Add(new InvasionArena(_fleet.Sector.System.Colony, _fleet.Owner));
                            _ = _invasionLocations.Add(_fleet.Location);
                        }
                    }
                    //else
                    //{
                    //    _text = "Step_8006:; No Invasion available due to no system at " + _fleet.Location + blank + _fleet.Name;
                    //    if (_writeDirectly) Console.WriteLine(_text);
                    //    //GameLog.Core.SystemAssault.InfoFormat(_text);
                    //}
                }
            }

            foreach (List<CombatAssets> combat in _combats)
            {
                _ = CombatReset.Reset();
                _text = "Step_8011:; ---- COMBAT OCCURED GameEngine --------------------";
                Console.WriteLine(_text);
                //GameLog.Core.Combat.DebugFormat(_text);
                OnCombatOccurring(combat);
                _ = CombatReset.WaitOne();

            }

            foreach (InvasionArena invasion in _invasions)
            {
                _ = CombatReset.Reset();
                _text = "Step_8021:; ---- INVASION OCCURED GameEngine --------------------";
                Console.WriteLine(_text);
                //GameLog.Core.Combat.DebugFormat(_text);
                OnInvasionOccurring(invasion);
                if (invasion.Invader.IsHuman)
                {
                    _ = CombatReset.WaitOne();
                }
            }

            List<Fleet> invadingFleets = _invasions
                .SelectMany(o => o.InvadingUnits)
                .OfType<InvasionOrbital>()
                .Where(o => !o.IsDestroyed)
                .Select(o => o.Source)
                .OfType<Ship>()
                .Select(o => o.Fleet)
                .Distinct()
                .ToList();

            foreach (Fleet invadingFleet in invadingFleets)
            {
                if (invadingFleet.Order is AssaultSystemOrder assaultOrder && !assaultOrder.IsValidOrder(invadingFleet))
                {
                    invadingFleet.SetOrder(invadingFleet.GetDefaultOrder());
                }
            }

            //_ = ParallelForEach(GameContext.Current.Universe.Find<Colony>(), c =>
            foreach (var c in GameContext.Current.Universe.Find<Colony>())
            {
                GameContext.PushThreadContext(_game);
                try { c.RefreshShielding(true); }
                finally { _ = GameContext.PopThreadContext(); }
            }
            ;
            //});
        }
        #endregion

        #region DoPopulation() Method
        void Do_16_Population(GameContext _game)
        {
            string _turnnumber = GameContext.Current.TurnNumber.ToString();
            string _text;
            bool _writeDirectly = true;
            //_ = ParallelForEach(GameContext.Current.Civilizations, _civ =>
            foreach (var _civ in GameContext.Current.Civilizations)
            {
                GameContext.PushThreadContext(_game);
                try
                {
                    CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ.CivID];
                    _civM.TotalPopulation.Reset();

                    //_text = "";

                    foreach (Colony _colony in _civM.Colonies)
                    {
                        _colony.AI_is_handling_colony_instead_of_Human_Player = GameEngine.AI_IsPlayer_AI_Controlled;
                        _colony.Population.Maximum = _colony.Population_Max;

                        int popChange = 0;
                        int foodDeficit;

                        _ = _colony.FoodReserves.AdjustCurrent(_colony.GetProductionOutput(ProductionCategory.Food));
                        foodDeficit = Math.Min(_colony.FoodReserves.CurrentValue - _colony.Population.CurrentValue, 0);
                        _ = _colony.FoodReserves.AdjustCurrent(-1 * _colony.Population.CurrentValue);
                        _colony.FoodReserves.UpdateAndReset();

                        /*
                         * If there is not enough food to feed the population, we need to kill off some of the
                         * population due to starvation.  Otherwise, we increase the population according to the
                         * growth rate if we did not suffer a loss due to starvation during the previous turnnumber.
                         * We want to ensure that there is a 1-turnnumber period between population loss and recovery.
                         */
                        //if (_colony.Name == "Ledos")
                        //    ; // ddd;

                        Percentage growthRate = _colony.GrowthRate;


                        if (foodDeficit < 0)
                        {
                            popChange = -(int)Math.Floor(0.1 * Math.Sqrt(Math.Abs(_colony.Population.CurrentValue * foodDeficit)));
                            _text = string.Format(ResourceManager.GetString("SITREP_STARVATION"), _colony.Name, GameEngine.LocationString(_colony.Location.ToString()));
                            _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Red));
                            //_civM_1.SitRepEntries.Add(new StarvationSitRepEntry(_civ, _colony));

                            _colony.Health.AdjustCurrent(-3);
                            _colony.Health.UpdateAndReset();

                            _colony.Morale.AdjustCurrent(-2);
                            _colony.Morale.UpdateAndReset();
                        }
                        else
                        {
                            // minimum growth of 1.0, otherwise minors and even Majors stays and begin value e.g. 16 (not getting more!!)
                            popChange = (int)Math.Ceiling(1 + growthRate * _colony.Population.CurrentValue);  // minimum growth of 1.0

                        }

                        if (popChange < 0 && growthRate < 0 && GameContext.Current.TurnNumber > 2)
                        {
                            _text = string.Format(ResourceManager.GetString("SITREP_POPULATION_DYING"), _colony.Name, GameEngine.LocationString(_colony.Location.ToString()));
                            _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Red));
                            //_civM_1.SitRepEntries.Add(new PopulationDyingSitRepEntry(_civ, _colony));

                            _colony.Health.AdjustCurrent(-2);
                            _colony.Health.UpdateAndReset();

                            _colony.Morale.AdjustCurrent(-3);
                            _colony.Morale.UpdateAndReset();

                        }

                        if (popChange > 12) // popGrowth limited to 12
                        {
                            popChange = 12;
                        }

                        int newPopulation = _colony.Population.AdjustCurrent(popChange);

                        // TODO: We need to figure out how to deal with a civilization having no _colonies
                        // and no _colony ships
                        if (_colony.Population.CurrentValue == 0)
                        {
                            _text = "Step_3277:; " + GameEngine.LocationString(_colony.Location.ToString())
                            + " " + _colony.Name
                            + " > Population have died from illness, and the _colony has been lost.";

                            _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Red));
                            //_civM_1.SitRepEntries.Add(new PopulationDiedSitRepEntry(_colony.Owner, _colony.Sector.Location, _note));
                            _colony.Destroy();
                            _civM.EnsureSeatOfGovernment();
                            return;
                        }
                        _colony.Population.UpdateAndReset();
                        _ = _civM.TotalPopulation.AdjustCurrent(_colony.Population.CurrentValue);


                        int newLabors = _colony.GetAvailableLabor() / 10;
                        int curPop = _colony.Population.CurrentValue;
                        int maxPop = _colony.Population_Max;

                        if (popChange > 0 && newLabors > 0)
                        {
                            while (newLabors > 0 && _colony.Facilities_Total2_Industry > _colony.Facilities_Active2_Industry)
                            {
                                _ = _colony.Facility_Activate(ProductionCategory.Industry);
                                newLabors -= 1;
                                _text = GameEngine.LocationString(_colony.Location.ToString()) + " " + _colony.Name
                                + " > Population growing (now " + curPop + " max. " + maxPop
                                + " ) - one labor unit was sent to Industry Production"
                                //+ " at " + 
                                ;

                                //_civM_1.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Gray));


                                Console.WriteLine("Step_3281:; Turn " + _turnnumber + ": " + _text);

                                //GameLog.Core.CombatDetails.DebugFormat("Step_3281:; " + _text);

                            }
                        }

                        if (popChange > 0 && newLabors > 0)
                        {
                            while (newLabors > 0 && _colony.Facilities_Total4_Research > _colony.Facilities_Active4_Research)
                            {
                                _ = _colony.Facility_Activate(ProductionCategory.Research);
                                newLabors -= 1;
                                _text = GameEngine.LocationString(_colony.Location.ToString()) + " " + _colony.Name
                                + " > Population growing (now " + curPop + " max. " + maxPop
                                + " ) - one labor unit was sent to Research Facility"
                                //+ " at " + GameEngine.LocationString(_colony.Location.ToString()) + blank + _colony.Name
                                ;


                                //_civM_1.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Gray));
                                Console.WriteLine("Step_3282:; Turn " + _turnnumber + ": " + _text);
                                //GameLog.Core.CombatDetails.DebugFormat("Step_3282:; " + _text);
                            }
                        }

                        if (popChange > 0 && newLabors > 0)
                        {
                            while (newLabors > 0 && _colony.Facilities_Total5_Intelligence > _colony.Facilities_Active5_Intelligence)
                            {
                                _ = _colony.Facility_Activate(ProductionCategory.Intelligence);
                                newLabors -= 1;
                                _text = GameEngine.LocationString(_colony.Location.ToString()) + " " + _colony.Name
                                + " > Population growing (now " + curPop + " max. " + maxPop
                                  + " ) - one labor unit was sent to Intelligence Facility"
                                  //+ " at " + GameEngine.LocationString(_colony.Location.ToString()) + " " + _colony.Name
                                  ;

                                //_civM_1.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Gray));
                                Console.WriteLine("Step_3283:; Turn " + _turnnumber + ": " + _text);
                                //GameLog.Core.CombatDetails.DebugFormat("Step_3283:; " + _text);
                            }
                        }

                        if (popChange > 0 && newLabors > 0)
                        {
                            while (newLabors > 0 && _colony.Facilities_Total3_Energy > _colony.Facilities_Active3_Energy)
                            {
                                _ = _colony.Facility_Activate(ProductionCategory.Energy);
                                newLabors -= 1;
                                _text = _colony.LocationStringColony + " " + _colony.Name
                                + " > Population growing (now " + curPop + " max. " + maxPop
                                    + " ) - one labor unit was sent to Energy Production"
                                    //+ " at " + GameEngine.LocationString(_colony.Location.ToString()) + " " + _colony.Name
                                    ;

                                //_civM_1.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Gray));
                                //Console.WriteLine("Step_3284:; Turn " + _turnnumber + ": " + _text);
                            }
                        }

                        if (popChange > 0 && newLabors > 0)
                        {
                            while (newLabors > 0 && _colony.Facilities_Total1_Food > _colony.Facilities_Active1_Food)
                            {
                                _ = _colony.Facility_Activate(ProductionCategory.Food);
                                newLabors -= 1;
                                _text = GameEngine.LocationString(_colony.Location.ToString()) + " " + _colony.Name
                                + " > Population growing (now " + curPop + " max. " + maxPop
                                + " ) - one labor unit was sent to Food Production"
                                //+ " at " + GameEngine.LocationString(_colony.Location.ToString()) + " " + _colony.Name
                                ;

                                //_civM_1.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Gray));
                                Console.WriteLine("Step_3285:; Turn " + _turnnumber + ": " + _text);
                            }
                        }

                        int availableLaborUnits = _colony.GetAvailableLabor() / 10;
                        _text = GameEngine.LocationString(_colony.Location.ToString()) /*+ " " + _colony.Name*/
                        + " > Labor Pool: " + availableLaborUnits
                        + " - Food: " + _colony.Facilities_Active1_Food + " / " + _colony.Facilities_Total1_Food
                        + " - Industry: " + _colony.Facilities_Active2_Industry + " / " + _colony.Facilities_Total2_Industry
                        + " - Energy: " + _colony.Facilities_Active3_Energy + " / " + _colony.Facilities_Total3_Energy
                        + " - Research: " + _colony.Facilities_Active4_Research + " / " + _colony.Facilities_Total4_Research
                        + " - Intel: " + _colony.Facilities_Active5_Intelligence + " / " + _colony.Facilities_Total5_Intelligence
                        + " - Pop: " + GameEngine.Do_x_Digit_String(3, _colony.Population.CurrentValue.ToString())
                        + " / " + _colony.Population_Max
                        + "  for " + _colony.Name
                        ;


                        if (_civM.Civilization.CivID == _colony.Owner.CivID)
                        {
                            _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Brown));
                        }
                        //Console.WriteLine("Step_3287:; Turn " + _turnnumber + ": " + _text);


                        if (_colony.Population.CurrentValue < _colony.Population.Maximum)
                        {
                            ProductionFacilityDesign foodFacilityType = _colony.GetFacilityType(ProductionCategory.Food);
                            if ((foodFacilityType != null) && (_colony.GetAvailableLabor() >= foodFacilityType.LaborCost))
                            {
                                int popInThreeTurns = Math.Min(_colony.Population.Maximum,
                                    (int)(newPopulation * (1 + _colony.GrowthRate) * (1 + _colony.GrowthRate) * (1 + _colony.GrowthRate)));
                                while (popInThreeTurns > _colony.GetProductionOutput(ProductionCategory.Food))
                                {
                                    if (!_colony.Facility_Activate(ProductionCategory.Food))
                                    {
                                        break;
                                    }
                                }
                            }
                        }

                        while (_colony.Facility_Activate(ProductionCategory.Industry))
                        {
                            continue;
                        }


                        int healthBonus = (from building in _colony.Buildings
                                           where building.IsActive
                                           from bonus in building.BuildingDesign.Bonuses
                                           where bonus.BonusType == BonusType.PercentPopulationHealth
                                           select bonus.Amount).Sum();
                        //int _healthPlus = _colony.Health; * healthBonus;

                        if (healthBonus > 0)
                        {
                            healthBonus = 1 + (healthBonus / 10);
                            if (healthBonus < 1)
                                healthBonus = 1;
                            _colony.Health.AdjustCurrent(healthBonus);
                            _colony.Health.UpdateAndReset();
                        }

                    }

                    _civM.EnsureSeatOfGovernment();
                }
                catch (Exception e)
                {
                    _text = "Step_3285:; Exception on Do_23_Morale";
                    if (_writeDirectly) Console.WriteLine(_text);
                    GameLog.Core.General.ErrorFormat(_text);
                    GameLog.Core.General.Error(e);
                }
                finally
                {
                    _ = GameContext.PopThreadContext();
                }
            }
            ;
        }
        #endregion

        #region DoResearch() Method
        private void Do_17_Research(GameContext _game)
        {
            string _newline = Environment.NewLine;
            string _text = "";
            string _full_research_text = "";
            //_ = ParallelForEach(GameContext.Current.Civilizations, _civ =>
            //  {
            foreach (Civilization _civ in GameContext.Current.Civilizations)
            {
                if (_civ == null)
                    continue;



                GameContext.PushThreadContext(_game);
                CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ.CivID];

                //if (_civM_1 == null)
                //    goto NoCivM;

                try
                {
                    //CivilizationManager _civM_1 = GameContext.Current.CivilizationManagers[_civ.CivID];
                    if (_civM == null)
                        goto NoCivM;

                    int _rp = 2 + _civM.Colonies.Sum(c => c.GetProductionOutput(ProductionCategory.Research));

                    float[] _research_mod = { -0.02f, +0.02f, +0.03f, +0.01f, -0.02f, -0.03f };
                    //float _research_mod_0 = -0.01f;
                    //float _research_mod_1 = +0.02f;
                    //float _research_mod_2 = +0.03f;
                    //float _research_mod_3 = +0.01f;
                    //float _research_mod_4 = -0.02f;
                    //float _research_mod_5 = -0.03f;

                    //if (GameContext.Current.TurnNumber / 2 == (float)GameContext.Current.TurnNumber / 2)
                    //{
                    //if (!_civM_1.Civilization.IsHuman) 
                    if (_civM.Civilization.IsHuman
                        && GameEngine.AI_IsPlayer_AI_Controlled == false)  // Do_17_Research
                    {

                    }
                    else // AI handles the distribution
                    {
                        //_civM.Research.Distributions[0].SetValueInternal(0.16f);
                        //_civM.Research.Distributions[1].SetValueInternal(0.19f); // these 3 are more important
                        //_civM.Research.Distributions[2].SetValueInternal(0.20f);
                        //_civM.Research.Distributions[3].SetValueInternal(0.18f);
                        //_civM.Research.Distributions[4].SetValueInternal(0.14f);
                        //_civM.Research.Distributions[5].SetValueInternal(0.13f);

                        _text = "Step_3774:; Research "
                                //+ " > Total= " + _civM.TotalResearch.CurrentValue
                                //+ "; Avr= " + _average_research
                                //+ "; Cumu= " + _civM.Research.CumulativePoints
                                //+ "; A= " + _civM.Research.Distributions[1].Value
                                //+ "; A= " + _civM.Research.Distributions[2].Value
                                //+ "; A= " + _civM.Research.Distributions[3].Value
                                //+ "; A= " + _civM.Research.Distributions[4].Value
                                //+ "; A= " + _civM.Research.Distributions[5].Value
                                //+ "; A= " + _civM.Research.Distributions[6].Value
                                + "; Fi0= " + _civM.Research.GetTechLevel(0).ToString()
                                + "; Fi1= " + _civM.Research.GetTechLevel(1).ToString()
                                + "; Fi2= " + _civM.Research.GetTechLevel(2).ToString()
                                + "; Fi3= " + _civM.Research.GetTechLevel(3).ToString()
                                + "; Fi4= " + _civM.Research.GetTechLevel(4).ToString()
                                + "; Fi5= " + _civM.Research.GetTechLevel(5).ToString()
                                //+ "; 6= " + _civM.Research.GetTechLevel(6).ToString()
                                //+ "; 6= " + _civM.Research.GetCurrentProject(5).Progress
                                + "  for " + _civM.A_Info_CivM
                                //+ " > Total=" + _civM.Research.

                                ;
                        //Console.WriteLine(_text);
                        _full_research_text += _text + _newline;


                        float _average_research = 0;
                        float _total_distribution = 100;
                        float _distribution_correct = 0;

                        //if (_civM.Civilization.Key == "FEDERATION")
                        //{
                        //    Debugger.Break();
                        //}

                        for (int i = 0; i < 6; i++)
                        {
                            _average_research += _civM.Research.GetTechLevel(i);
                            _total_distribution -= _civM.Research.Distributions[i].Value * 100;

                        }
                        _distribution_correct = _total_distribution / 6 * -1;
                        //if (_total_distribution < 0)
                        //{
                        //    _distribution_correct = _total_distribution + 0.16f * -1; // = minus 83% 
                        //}
                        //if (_total_distribution > 100)
                        //{
                        //    _distribution_correct = 100 / _total_distribution * -1;
                        //}


                        _average_research = _average_research /** 10*/ / 6;

                        //float _available_redistribute = 0.12f;

                        // 160 / 6 = 26,66666666666667

                        //string _proj1 = _civM.Research.GetCurrentProject(0).ToString();
                        //int _proj1_lvl = _civM.Research.GetTechLevel(0);

                        //while (_available_redistribute > 0.0f)
                        //{
                        //float _new_value = 0f;

                        //if (_civM.Civilization.Key == GameEngine.Played_or_Tested_Civ())
                        //{
                        //    Debugger.Break();
                        //}

                        for (int i = 0; i < 6; i++)
                        {
                            float _research_modifier = _research_mod[i];
                            if ((float)_civM.Research.GetTechLevel(i) > _average_research)
                            {
                                float _current_value = _civM.Research.Distributions[i].Value/* - _distribution_correct*/;
                                if (_current_value > 1f)
                                {
                                    _current_value = 1f;
                                }
                                float _new_value = ((_current_value
                                    + 0.01f)/* * 100*/) - 0.02f + _research_modifier;
                                //Console.WriteLine("Step_3779:; i= " + i + ", _new_value= " + _new_value);
                                //if (_new_value < 0f)
                                //{
                                //    _new_value = 0f; // below: minus 0.02 plus modifier max. minus 0.03
                                //}
                                //else
                                //{
                                if (_new_value > 1f)
                                {
                                    _new_value = 1f;
                                }
                                //}
                                //_available_redistribute -= 0.2f;
                                _civM.Research.Distributions[i].SetValueInternal(_new_value);
                                //Console.WriteLine("Step_3779:; i= " + i + ", _new_value= " + _new_value);
                            }
                            else
                            {
                                //if ((float)_civM.Research.GetTechLevel(i) < _average_research)
                                //{
                                float _current_value = _civM.Research.Distributions[i].Value/* - _distribution_correct*/;
                                if (_current_value > 1f)
                                {
                                    _current_value = 1f;
                                }
                                if (_current_value < 0f)
                                {
                                    _current_value = 0f;
                                }
                                float _new_value = ((_current_value + 0.01f)/* * 100*/) + 0.02f + _research_modifier;
                                //Console.WriteLine("Step_3778:; i= " + i + ", _new_value= " + _new_value);
                                if (_new_value < 0f)
                                {
                                    _new_value = 0f;
                                }
                                else
                                {
                                    if (_new_value > 1f)
                                    {
                                        _new_value = 1.02f;
                                    }
                                    //if (_new_value < 0f)
                                    //{
                                    //    _new_value = 0f;
                                    //}
                                }

                                //_available_redistribute -= 0.2f;
                                if (i == 0)
                                {
                                    _new_value -= 0.01f;
                                }

                                _civM.Research.Distributions[i].SetValueInternal(_new_value);
                                //Console.WriteLine("Step_3778:; i= " + i + ", _new_value= " + _new_value);
                            }
                        }

                        //_civM.Research.Report_Research_Distribution(_civM);

                        float _new_total =
                                _civM.Research.Distributions[0].Value
                                + _civM.Research.Distributions[1].Value
                                + _civM.Research.Distributions[2].Value
                                + _civM.Research.Distributions[3].Value
                                + _civM.Research.Distributions[4].Value
                                + _civM.Research.Distributions[5].Value
                                ;

                        //    if (_civM.Civilization.Key == "FEDERATION")
                        //    {
                        //    Debugger.Break();
                        //}

                        if (_civM.Civilization.Key == GameEngine.Played_or_Tested_Civ())
                        {
                            //Debugger.Break();
                        }

                        while (_new_total > 1f)
                        {
                            Random rnd = new Random();
                            int zahl = rnd.Next(6);
                            for (int j = 0; j < 6; j++)
                            {
                                var _old_value = _civM.Research.Distributions[zahl].Value;
                                //float _new_value = (100 / 7 + (5 - j)) / 100f;
                                _civM.Research.Distributions[zahl].SetValueInternal(_old_value - 0.01f);

                                _new_total -= 0.01f;

                                //_civM.Research.Report_Research_Distribution(_civM);
                            }
                        }

                        //_civM.Research.Report_Research_Distribution(_civM);

                        if (_new_total > 1.01f)
                        {
                            for (int j = 0; j < 6; j++)
                            {

                                float _new_value = (100 / 7 + (+5 - j)) / 100f;
                                _civM.Research.Distributions[j].SetValueInternal(_new_value);
                            }

                        }

                        if (_new_total < 0f)
                        {
                            for (int j = 0; j < 6; j++)
                            {

                                float _new_value = (100 / 7 + (5 - j)) / 100f;
                                _civM.Research.Distributions[j].SetValueInternal(_new_value);

                                _civM.Research.Report_Research_Distribution(_civM);
                                //                            _text = "Step_3776:; Research "

                                //+ "; R1= " + _civM.Research.Distributions[0].Value
                                //+ "; R2= " + _civM.Research.Distributions[1].Value
                                //+ "; R3= " + _civM.Research.Distributions[2].Value
                                //+ "; R4= " + _civM.Research.Distributions[3].Value
                                //+ "; R5= " + _civM.Research.Distributions[4].Value
                                //+ "; R6= " + _civM.Research.Distributions[5].Value
                                //+ "  for " + _civM.A_Info_CivM

                                //;
                                //                            Console.WriteLine(_text);
                            }

                        }

                        //}
                        //_available_redistribute = 0;

                    }






                    IEnumerable<Ship> scienceShips = _game.Universe.Find<Ship>(UniverseObjectType.Ship)
                        .Where(s => s.OwnerID == _civM.CivilizationID
                        && s.ShipType == ShipType.Science).ToList();

                    foreach (var item in scienceShips)
                    {
                        try
                        {
                            _rp += ScienceShipsGainResearch(item);
                            item.Fleet.Order = FleetOrders_All.MissionOrder;
                            item.Fleet.Activity = UnitActivity.Mission;
                        }
                        catch
                        {
                            Debugger.Break();
                        }

                    }

                    _text = Environment.NewLine + "Step_8766:; " + _civ.Name + " > Research.UpdateResearch"
                        + " with RP= " + _rp
                        + ", before= " + _civM.Research.CumulativePoints

                        ;
                    //if (_writeDirectly) Console.WriteLine(_text);



                    _civM.Research.UpdateResearch(_rp);

                    _text = /*_newline + */"Step_8767:; " + _civ.Name + " > Research.UpdateResearch"
                        + " with RP= " + _rp
                        + ", after= " + _civM.Research.CumulativePoints

                        ;
                    //if (_writeDirectly) Console.WriteLine(_text);

                NoCivM:;
                    //Console.WriteLine("Step_8768:; ---");
                }
                catch (Exception e)
                {
                    _text = "Step_8769:; > ERROR on Do_17_Research for " + _civ.Name;
                    //if (_writeDirectly) 
                    Console.WriteLine(_text);
                    GameLog.Core.General.ErrorFormat(_text);
                    GameLog.Core.General.Error(string.Format("Do_17_Research failed for {0}", _civ.Name), e);
                    Debugger.Break();
                }
                finally
                {
                    _ = GameContext.PopThreadContext();


                }

                //};
                //}
                //catch (Exception e)
                //{
                //    // Check TechObj for correct (formatted) values for ScienceAbility and ScanStrength
                //    GameLog.Core.Research.ErrorFormat(string.Format("##### There was a problem conducting research"), // for {0} {1}",
                //          //scienceShip.ObjectID, scienceShip.Name),
                //          e);
                //}
                //finally
                //{
                //_ = GameContext.PopThreadContext();
                //}
            }
            Console.WriteLine(_full_research_text + " from Step_3777");
        }

        private int ScienceShipsGainResearch(Ship scienceShip)
        {
            //string _newline = Environment.NewLine;
            string _text;

            //always problems with Science ships because so after it Research breaks
            try
            {

                //_text = "Step_8765:; Do_17_Research... First: each science ship";
                //Console.WriteLine(/*"Step_8765:; " + */_text);

                //IEnumerable<Ship> scienceShips = _game.Universe.Find<Ship>(UniverseObjectType.Ship).Where(s => s.ShipType == ShipType.Science).ToList();

                ////_ = ParallelForEach(scienceShips, scienceShip =>
                //foreach (var scienceShip in scienceShips)
                //{
                //GameContext.PushThreadContext(_game);
                if (scienceShip.Sector.System == null)
                {
                    return 0;
                }
                //GameLog.Core.Research.DebugFormat("{0} {1} is conducting research in {2}...",
                //    scienceShip.ObjectID, scienceShip.Name, scienceShip.Sector);


                CivilizationManager owner = GameContext.Current.CivilizationManagers[scienceShip.Owner];
                StarType starType = scienceShip.Sector.System.StarType;
                if (scienceShip.Location == owner.HomeSystem.Location)
                {
                    return 0;
                    //return;
                }

                int researchGained = (int)(scienceShip.ShipDesign.ScanStrength * scienceShip.ShipDesign.ScienceAbility) + 10;
                researchGained += 1;
                //scienceShip

                // works GameLog.Core.Research.DebugFormat("Turn {3}: Base research gained for {0} {1} is {2}",
                //scienceShip.ObjectID, scienceShip.Name, researchGained, GameContext.Current.TurnNumber);
                //_text = 
                string _starType = "";
                switch (starType)
                {
                    case StarType.Nebula:
                        researchGained *= 20;  // multiplied with 5
                        _starType = ResourceManager.GetString("STAR_TYPE_NEBULA");
                        break;
                    //// 10 Points for...
                    case StarType.Blue:
                        researchGained *= 4;
                        _starType = ResourceManager.GetString("STAR_TYPE_BLUE");
                        break;
                    case StarType.Orange:
                        researchGained *= 4;
                        _starType = ResourceManager.GetString("STAR_TYPE_ORANGE");
                        break;
                    case StarType.Red:
                        researchGained *= 4;
                        _starType = ResourceManager.GetString("STAR_TYPE_RED");
                        break;
                    case StarType.White:
                        researchGained *= 4;
                        _starType = ResourceManager.GetString("STAR_TYPE_WHITE");
                        break;
                    case StarType.Yellow:
                        researchGained *= 4;
                        _starType = ResourceManager.GetString("STAR_TYPE_Yellow");
                        break;

                    // 15 points for ...
                    case StarType.XRayPulsar:
                        researchGained *= 15;
                        _starType = ResourceManager.GetString("STAR_TYPE_XRAYPULSAR");
                        break;
                    case StarType.RadioPulsar:
                        researchGained *= 15;
                        _starType = ResourceManager.GetString("STAR_TYPE_QUASAR");
                        break;
                    case StarType.NeutronStar:
                        researchGained *= 15;
                        _starType = ResourceManager.GetString("STAR_TYPE_NEUTRONSTAR");
                        break;

                    // 20 points for ...
                    case StarType.BlackHole:
                        researchGained *= 20;
                        _starType = ResourceManager.GetString("STAR_TYPE_BLACK_HOLE");
                        break;
                    case StarType.Quasar:
                        researchGained *= 20;
                        _starType = ResourceManager.GetString("STAR_TYPE_QUASAR");
                        break;

                    // 30 points for ...
                    case StarType.Wormhole:
                        researchGained *= 30;
                        _starType = ResourceManager.GetString("STAR_TYPE_WORMHOLE");
                        break;

                    default:
                        researchGained = 1;
                        break;
                }

                //int gained = 13 - GameContext.Current.CivilizationManagers[scienceShip.Owner].AverageTechLevel;

                //researchGained += 20;  // base value for bigger impact on lower techlevel

                //GameContext.Current.CivilizationManagers[scienceShip.Owner].Research.UpdateResearch(researchGained);
                //_ = GameContext.PopThreadContext();


                //works   GameLog.Core.Research.DebugFormat("{0} {1} gained {2} research points for {3} by studying the {4} in {5}",
                //    scienceShip.ObjectID, scienceShip.Name, researchGained, owner.Civilization.Key, starType, scienceShip.Sector);

                if (researchGained < 2)
                {
                    _text = string.Format(ResourceManager.GetString("SITREP_RESEARCH_SCIENCE_SHIP_RESULT_UNKNOWN"));
                }
                else
                {
                    _text = string.Format(ResourceManager.GetString("SITREP_RESEARCH_SCIENCE_SHIP"),
                  GameEngine.LocationString(scienceShip.Sector.Location.ToString()), scienceShip.Name, scienceShip.ObjectID, researchGained, _starType);
                    //{0} > Science Ship {2} {1} gained {3} research points studying this {4}.
                }

                GameContext.Current.CivilizationManagers[owner].SitRepEntries.Add(new
                        ReportEntry_CoS(owner.Civilization, scienceShip.Location, _text, "", "", SitRepPriority.Gray));
                //              GameContext.Current.CivilizationManagers[owner].SitRepEntries.Add(new
                //ScienceShipResearchGainedSitRepEntry(owner.Civilization, scienceShip, researchGained));
                Console.WriteLine("Step_8765:; " + _text + "; Research:CurrentValue= " + owner.Research.CumulativePoints.CurrentValue);

                return researchGained;


            }
            catch (Exception ex)
            {
                _text = "Problem at DoResearchForScienceShip";
                Console.WriteLine("Step_8766:; " + _text + Environment.NewLine + ex);

                return 0;
            }

            //End of foreach ScienceShip


        }
        //            catch (Exception e)
        //            {
        //                // Check TechObj for correct (formatted) values for ScienceAbility and ScanStrength
        //                GameLog.Core.Research.ErrorFormat(string.Format("##### There was a problem conducting research"), // for {0} {1}",
        //                                                                                                                  //scienceShip.ObjectID, scienceShip.Name),
        //                      e);
        //return 0;
        //            }

        #endregion

        #region DoMapUpdates() Method
        private void Do_24_MapUpdates(GameContext _game)
        {
            Do_24a_SectorClaims(_game);

            GameContext.PushThreadContext(_game);
            string _text;

            SectorMap _map = _game.Universe.Map;

            Task<int[,]> interference = new Task<int[,]>(() =>
            {
                int[,] array = new int[_map.Width, _map.Height];

                GameContext.PushThreadContext(_game);
                try
                {
                    foreach (StarSystem starSystem in _game.Universe.Find(UniverseObjectType.StarSystem).Cast<StarSystem>())
                    {
                        StarHelper.ApplySensorInterference(array, starSystem);
                    }
                }
                finally
                {
                    _ = GameContext.PopThreadContext();
                }

                return array;
            });

            interference.Start();

            var _col = GameContext.Current.Universe.Objects.OfType<Colony>().ToArray();
            //string _col_name;
            List<string> _col_name_list = new List<string>();

            //for (int i = 0; i < _col.Count(); i++)
            //{
            //    if (_col.Any().ToString() == _col)
            //}

            foreach (Colony col in _col)
            {
                string to_check = col.Location.ToString();
                bool exists = _col_name_list.Any(n => n.ToString() == to_check);
                if (exists)
                {
                    _text = "Step_3459:; ### Problem (doubled) with " + to_check;

                    //if (_writeDirectly_Colony) 
                    Console.WriteLine(_text);
                    col.Name += " I";
                    //_colony_full_Report += _text + _newline;
                }
            }


            //_ = ParallelForEach(_game.Civilizations, _civ =>
            //  {



            foreach (Civilization civ in GameContext.Current.Civilizations)
            {


                GameContext.PushThreadContext(_game);
                try
                {
                    HashSet<MapLocation> _fuel_locations = new HashSet<MapLocation>();
                    CivilizationManager _civM = _game.CivilizationManagers[civ];
                    CivilizationMapData _map_data = _civM.MapData;

                    _map_data.ResetScanStrengthAndFuelRange();
                    //_fleets
                    foreach (Fleet _fleet in _game.Universe.FindOwned<Fleet>(civ))
                    {
                        //GameLog.Core.MapData.DebugFormat("UpgradeScanStrength from FLEET {0} {1} ({2}) at {3}, ScanStrength = {4}, Range = {5}", _fleet.ObjectID, _fleet.Name, 
                        //    _fleet.Owner, _fleet.Location, _fleet.ScanStrength, _fleet.SensorRange);
                        _map_data.UpgradeScanStrength(
                              _fleet.Location,
                              _fleet.ScanStrength,
                              _fleet.SensorRange,
                              0,
                              1);
                    }
                    /*stations */
                    foreach (Station _station in _game.Universe.FindOwned<Station>(civ))
                    {
                        //GameLog.Core.MapData.DebugFormat("UpgradeScanStrength from STATION {0} {1} ({2}) at {3}, ScanStrength = {4}, Range = {5}", _station.ObjectID, _station.Name, 
                        //    _station.Owner, _station.Location, _station.StationDesign.ScanStrength, _station.StationDesign.SensorRange);
                        _map_data.UpgradeScanStrength(
                              _station.Location,
                              _station.StationDesign.ScanStrength,
                              _station.StationDesign.SensorRange,
                              0,
                              1);

                        _ = _fuel_locations.Add(_station.Location);
                        /* stations of other civs we can use to travel */
                        foreach (Civilization whoElse in _game.Civilizations)
                        {
                            List<Civilization> aggreableCivs = (from Civilization in GameContext.Current.Civilizations
                                                                where GameContext.Current.AgreementMatrix.IsAgreementActive(civ, whoElse, ClauseType.TreatyDefensiveAlliance) ||
                                                                      GameContext.Current.AgreementMatrix.IsAgreementActive(civ, whoElse, ClauseType.TreatyFullAlliance) ||
                                                                      GameContext.Current.AgreementMatrix.IsAgreementActive(civ, whoElse, ClauseType.TreatyAffiliation)
                                                                select whoElse).ToList();
                            if (aggreableCivs != null)
                            {
                                foreach (Civilization who in aggreableCivs)
                                {
                                    foreach (Station anotherStation in _game.Universe.FindOwned<Station>(who))
                                    {
                                        if (anotherStation != null)
                                        {
                                            _ = _fuel_locations.Add(anotherStation.Location);
                                        }
                                    }
                                }
                            }
                        }
                    }

                    foreach (Colony colony in _civM.Colonies)
                    {
                        int scanModifier = 0;

                        IEnumerable<int> scanBonuses = colony.Buildings
                            .Where(o => o.IsActive)
                            .SelectMany(o => o.BuildingDesign.Bonuses)
                            .Where(o => o.BonusType == BonusType.ScanRange)
                            .Select(o => o.Amount);

                        if (scanBonuses.Any())
                        {
                            scanModifier = scanBonuses.Max();
                        }

                        //GameLog.Core.MapData.DebugFormat("UpgradeScanStrength from COLONY {0} {1} ({2}) at  {3}, ScanStrength = {4}, Range = {5}", _colony.ObjectID, _colony.Name, 
                        //    _colony.Owner, GameEngine.LocationString(_colony.Location.ToString()), 1 + scanModifier, 1 + scanModifier);  
                        _map_data.UpgradeScanStrength(
                              colony.Location,
                              1 + scanModifier,
                              1 + scanModifier,
                              0,
                              1);

                        if (colony.Shipyard != null)
                        {
                            _ = _fuel_locations.Add(colony.Location);
                        }
                    }

                    for (int x = 0; x < _map.Width; x++)
                    {
                        for (int y = 0; y < _map.Height; y++)
                        {
                            Sector sector = _map[x, y];

                            foreach (MapLocation fuelLocation in _fuel_locations)
                            {
                                _map_data.UpgradeFuelRange(
                                    sector.Location,
                                    MapLocation.GetDistance(fuelLocation, sector.Location));
                            }
                        }
                    }

                    _map_data.ApplyScanInterference(interference.Result);
                }
                catch (Exception e)
                {
                    GameLog.Core.General.ErrorFormat(string.Format("DoMapUpdate failed for {0}",
                        civ.Name),
                        e);
                }
                finally
                {
                    _ = GameContext.PopThreadContext();
                }
                //});
            }
            ;
        }
        #endregion

        #region DoSectorClaims() Method
        private void Do_24a_SectorClaims(GameContext _game)
        {
            SectorMap _map = _game.Universe.Map;
            SectorClaimGrid _sectorClaims = _game.SectorClaims;

            _sectorClaims.ClearClaims();
            string _text;

            //_ = ParallelForEach(GameContext.Current.Civilizations.Where(o => o.IsEmpire).ToList(), _civ =>
            foreach (var _civ in GameContext.Current.Civilizations.Where(o => o.IsEmpire).ToList())
            {
                GameContext.PushThreadContext(_game);
                try
                {
                    CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ];

                    foreach (Colony _colony in _civM.Colonies)
                    {
                        int minX = _colony.Location.X;
                        int minY = _colony.Location.Y;
                        int maxX = _colony.Location.X;
                        int maxY = _colony.Location.Y;
                        int radius = Math.Min(_colony.Population.CurrentValue / 100, 3);

                        minX = Math.Max(0, minX - radius);
                        minY = Math.Max(0, minY - radius);
                        maxX = Math.Min(_map.Width - 1, maxX + radius);
                        maxY = Math.Min(_map.Height - 1, maxY + radius);

                        for (int x = minX; x <= maxX; x++)
                        {
                            for (int y = minY; y <= maxY; y++)
                            {
                                MapLocation location = new MapLocation(x, y);

                                int claimWeight = _colony.Population.CurrentValue / (MapLocation.GetDistance(location, _colony.Location) + 1);

                                if (claimWeight <= 0)
                                {
                                    continue;
                                }

                                lock (_sectorClaims)
                                {
                                    _sectorClaims.AddClaim(location, _civ, claimWeight);
                                    _text = "Step_7612:; claimWeight= " + GameEngine.Do_x_Digit_String(4, claimWeight.ToString())
                                        + " for Colony= " + GameEngine.LocationString(location.ToString())
                                        + " " + _colony.Name
                                        + ", Pop= " + _colony.Population.CurrentValue
                                        + " / by " + MapLocation.GetDistance(location, _colony.Location) + 1
                                        + ", Owner= " + _civ.Key

                                        ;
                                    Write_Console(_text);
                                }

                                _civM.MapData.SetScanned(location, true);
                                /* look for ships in violation of Non_Agression (no go into others space) treaty */
                                foreach (Civilization _civ2 in GameContext.Current.Civilizations)
                                {
                                    if (_civ2 == _civ)
                                        continue;
                                    if (GameContext.Current.AgreementMatrix.IsAgreementActive(_civ, _civ2, ClauseType.TreatyNonAggression))
                                    {
                                        GameLog.Core.DiplomacyDetails.DebugFormat("*******Looking for NonAggression Treaties*******");
                                        List<Fleet> _civ2_fleets = GameContext.Current.Universe.Find<Fleet>().Where(o => o.Owner == _civ2).ToList();
                                        foreach (Fleet fleet in _civ2_fleets)
                                        {
                                            if (_sectorClaims.GetOwner(fleet.Location) == _civ)
                                            {
                                                _text = "NonAggression Treaty violated for " + _civ + " vs " + _civ2;
                                                Console.WriteLine(_text);
                                                //GameLog.Core.DiplomacyDetails.DebugFormat("Got NonAggression Treaty for {0} vs {1}, trying for regard trust change and cancel treaties", _civ.Key, _civ2.Key);
                                                DiplomacyHelper.ApplyRegardChange("NonAggression Treaty violated", -40, _civ, _civ2);
                                                DiplomacyHelper.Apply_TrustChange("NonAggression Treaty violated", -40, _civ, _civ2);
                                                //var activeAgreements = GameContext.Current.AgreementMatrix[_civ.CivID, _civ2.CivID];
                                                /* cancel all agreements */
                                                //while (activeAgreements.Count > 0)
                                                //{
                                                //    BreakAgreementVisitor.BreakAgreement(activeAgreements[0]);
                                                //}
                                                /* sitrep for canceling all agreements */
                                                //if (_civ.IsEmpire)
                                                //{
                                                //    _civM_1.SitRepEntries.Add(new ViolateTreatySitRepEntry(_civ, _civ2));
                                                //    //_civM_1.SitRepEntries.Add(new ViolateTreatySitRepEntry(_civ2, _civ));
                                                //}
                                                ForeignPower foreignPower = new ForeignPower(_civ, _civ2);
                                                foreignPower.ViolateNonAggression(_civ2);
                                                ForeignPower otherForeignPower = new ForeignPower(_civ2, _civ);
                                                otherForeignPower.ViolateNonAggression(_civ2);
                                            }
                                        }
                                    }
                                    //GameLog.Core.MapData.DebugFormat("{0} (Colony owner: {1}): SetScanned to -> True ", location.ToString(), _colony.Owner);
                                }
                            }
                        }
                    }

                    if (_civ.IsHuman)
                    {
                        _civM.DesiredBorders = new ConvexHullSet(Enumerable.Empty<ConvexHull>());
                    }
                    //PlayerAI.CreateDesiredBorders(_civ);

                }
                catch (Exception e)
                {
                    _text = "Step_3458:; > ERROR on Do_24a_SectorClaims for " + _civ.Name
                        + Environment.NewLine + e.ToString()
                        ;
                    Console.WriteLine(_text);
                    GameLog.Core.General.ErrorFormat(_text);
                }
                finally
                {
                    _ = GameContext.PopThreadContext();
                }
            }
        }
        #endregion Do_24a_SectorClaims


        #region DoScrapping() Method
        void Do_18_Scrapping(GameContext _game)
        {
            GameContext priorThreadContext = GameContext.ThreadContext;
            GameContext.PushThreadContext(_game);
            try
            {
                foreach (TechObject scrappedObject in _game.Universe.Find<TechObject>().Where(o => o.Scrap))
                {
                    _ = _game.Universe.Scrap(scrappedObject);
                }

                IEnumerable<Colony> colonies = _game.Civilizations
                    .Select(o => _game.CivilizationManagers[o.CivID])
                    .SelectMany(o => o.Colonies);

                foreach (Colony colony in colonies)
                {
                    _ = _game.Universe.ScrapNonStructures(colony);
                }
            }
            finally
            {
                _ = GameContext.PopThreadContext();
            }
        }
        #endregion

        #region DoMaintenance() Method
        private void Do_19_Maintenance(GameContext _game)
        {
            string _newline = Environment.NewLine;
            string _text;
            bool _writeDirectly = true;
            //int turn = _game.TurnNumber;
            //_ = turn + 0; // dummy to avoid an unused for turnnumber or _game

            string _civMaintanceText = "";

            foreach (Civilization _civ in GameContext.Current.Civilizations)
            {
                CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ];
                foreach (Colony _colony in _civM.Colonies)
                {
                    int _energyPF_unused = _colony.Facilities_Total3_Energy - _colony.GetActiveFacilities(ProductionCategory.Energy);
                    //GameLog.Core.EnergyDetails.DebugFormat(" Turn {0}: {1} Energy Facilities unused at {2} {3} {4} "
                    //    , turnnumber
                    //    , _energyPF_unused
                    //    , _colony.Name
                    //    , _colony.Location
                    //    , _colony.Owner
                    //    );

                    if (_colony.Energy_Net < 0 && _energyPF_unused > 0)
                    {
                        _colony.HandlePF();  // for energy shortage try to increase energy
                    }

                    int _shutdowned = _colony.EnsureEnergyForBuildings();

                    if (_shutdowned > 0)
                    {
                        _text = "Step_3887:; Turn " + GameContext.Current.TurnNumber + " > "
                                + " Energy Shutdown for " + _shutdowned
                                //+ item.ObjectID + " "
                                //+ item.Name + " "
                                + " at " + GameEngine.LocationString(_colony.Location.ToString())
                                + " " + _colony.Name
                                + " " + _colony.Owner

                                ;
                        if (_writeDirectly) Console.WriteLine(_text);
                        _civMaintanceText += _text + _newline;
                        GameLog.Core.EnergyDetails.DebugFormat(_text);
                    }
                }

                int _civMaintance = 0;
                //string _civMaintanceText = "";
                foreach (TechObject item in GameContext.Current.Universe.FindOwned<TechObject>(_civ))
                {

                    if (item.Design.EncyclopediaCategory == Encyclopedia.EncyclopediaCategory.Ships || item.Design.EncyclopediaCategory == Encyclopedia.EncyclopediaCategory.Stations)
                    {
                        _civMaintance += item.Design.MaintenanceCost;

                        //works
                        _text = "Step_3880:; Turn " + GameContext.Current.TurnNumber + " > "
                            + item.Design.MaintenanceCost + " MaintenanceCost for "
                            + item.ObjectID + " "
                            + item.Name + " "
                            + item.Design + " at "
                            + item.Location + " "
                            + item.Owner
                            ;
                        //if (_writeDirectly) Console.WriteLine(_text);
                        _civMaintanceText += _text + _newline;
                        //GameLog.Core.Production.DebugFormat(_text);
                    }

                    // works
                    //if (_item.Design.MaintenanceCost > 0)
                    //    GameLog.Core.Credits.DebugFormat("Turn {0}: {4} MaintenanceCost for {1} {3} {2} at {5} {6}"
                    //        , GameContext.Current.TurnNumber
                    //        , _item.ObjectID
                    //        , _item.Name
                    //        , _item.Design
                    //    , _item.Design.MaintenanceCost
                    //    , _item.Location
                    //        , _item.Owner
                    //    );
                }

                _ = _civM.Credits.AdjustCurrent(_civMaintance * -1);

                // write > _civMaintanceText
                if (_civM.Civilization.IsHuman)
                {
                    _text = "Step_3286:; Credits > _civMaintance= " + _civMaintance + " for " + _civ.Name;
                    if (_writeDirectly) Console.WriteLine(_text);
                    //GameLog.Core.Production.DebugFormat(_text);
                    // --------------

                    Console.WriteLine("Step_3287:; no _output of _civMaintanceText");

                    //Console.WriteLine("Step_3287:; # begin of _civMaintanceText" + _newline + _civMaintanceText
                    //        /*+ _newline*/ + "Step_3287:; # end of _civMaintanceText");

                    //Debugger.Break();
                }

                _civM.MaintenanceCostLastTurn = _civMaintance;
                //_text = _item.Location
                //    + " > BuildProject costs " + _creditsCosts
                //    + " just for reducing credits..."
                //    ;
                //if (_writeDirectly) Console.WriteLine(_text);

                // works, values part of Log of CivsAndRaces
                //GameLog.Core.Credits.DebugFormat("Turn {0}: {3} _civMaintenanceCost for _civ {1} {2} "
                //    , GameContext.Current.TurnNumber
                //    , _civ.CivID
                //    , _civ.Key
                //    , _civMaintance
                //    );

                //foreach _station > deuterium ?


            }
        }
        #endregion

        #region DoProduction() Method
        private void Do_21_Production(GameContext _game)
        {
            /*
             * Break down production by civilization.  We want to use resources
             * from both the _colonies and the global reserves, so this is the
             * sensible way to do it.
             */
            int _civsToDo = 0; // for Debug
            _civsToDo = GameContext.Current.Civilizations.Count;
            string _creditsText;
            string _turnNumber = GameContext.Current.TurnNumber.ToString();
            string _newline = Environment.NewLine;
            string _text;
            bool _writeDirectly = true;

            foreach (Civilization _civ in GameContext.Current.Civilizations)
            {
                GameContext.PushThreadContext(_game);

                if (_civ == null)
                    continue;



                //GameLog.Core.Production.DebugFormat("#####################################################");
                //string _gameTurnNumber = GameContext.Current.TurnNumber.ToString();
                _text = "------------------------------------------------------------------------------";
                if (_writeDirectly) Console.WriteLine(_text);
                //GameLog.Core.Production.DebugFormat(_text);

                int civOfCivs = GameContext.Current.Civilizations.Count - _civsToDo + 1;

                _text = "Step_4150:; Turn " + GameContext.Current.TurnNumber
                    + ": ################ Do_21_Production for Civs (" + _civsToDo
                    + " to do): ####### > " + _civ.Name
                    //+ " - CivID = " + _civ.CivID
                    + " - " + civOfCivs + " of " + GameContext.Current.Civilizations.Count
                    ;
                Console.WriteLine(Environment.NewLine + _text);
                //GameLog.Core.Production.DebugFormat(_text);

                _civsToDo -= 1;

                try
                {
                    CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ.CivID];

                    if (_civM.SeatOfGovernment == null) // _civ might be sugjected
                    {
                        _text = "Step_4153:; Turn " + GameContext.Current.TurnNumber
                                + ": ################ Do_21_Production for Civs (" + _civsToDo
                                + " to do): ####### > " + _civ.Name
                                //+ " - CivID = " + _civ.CivID
                                + " - " + civOfCivs + " of " + GameContext.Current.Civilizations.Count
                                + " > Civ might be subjected"
                                ;
                        Console.WriteLine(Environment.NewLine + _text);
                        //GameLog.Core.Production.DebugFormat(_text);
                        continue;
                    }

                    List<Colony> _colonies = new List<Colony>(_civM.Colonies);

                    /*
                     * Update the civilization's treasury and resource stockpile to include anything that was
                     * generated by this _colony. *EVERYTHING* must be add to the global pool prior to checking
                     * for negative and possibly blocking production.
                     */
                    int _newCredits = _colonies.Sum(c => c.TaxCredits);
                    int _newIntelligenceDefense = _colonies.Sum(c => c.Intelligence_Net) * 3 / 10; // 30 % into Defense
                    int _newIntelligenceAttacking = _colonies.Sum(c => c.Intelligence_Net) * 7 / 10; // 70 % into AttackingAccumulation
                    int _newDeuterium = _colonies.Sum(c => c.Deuterium_Net);
                    int _newDilithium = _colonies.Sum(c => c.Dilithium_Net);
                    int _newDuranium = _colonies.Sum(c => c.Duranium_Net);

                    _text = "Resources Yields Empire: "
                        + "Dilithium= " + _newDilithium
                        + ", Deuterium= " + _newDeuterium
                        + ", Duranium= " + _newDuranium
                        ;
                    _civM.SitRepEntries.Add(new ReportEntry_NoAction(_civ, _text, _text, "", SitRepPriority.Gray));

                    // AI gets an advantage
                    if (!_civ.IsHuman)
                        _newCredits *= 2;

                    // Minors get an advantage of 4
                    if (!_civ.IsEmpire)
                        _newCredits *= 2;

                    _ = _civM.Credits.AdjustCurrent(_newCredits);
                    _ = _civM.TotalIntelligenceDefenseAccumulated.AdjustCurrent(_newIntelligenceDefense);
                    _ = _civM.TotalIntelligenceAttackingAccumulated.AdjustCurrent(_newIntelligenceAttacking);
                    _ = _civM.Resources.Deuterium.AdjustCurrent(_newDeuterium);
                    _ = _civM.Resources.Dilithium.AdjustCurrent(_newDilithium);
                    _ = _civM.Resources.Duranium.AdjustCurrent(_newDuranium);

                    _creditsText = _civM
                        + ": Tax= " + _newCredits;

                    _text = "Empire Intelligence Points: "
                            + "Production > " + _civM.TotalIntelligenceProduction
                            + ", available for Attack (press F5) > " + _civM.TotalIntelligenceAttackingAccumulated
                            + ", accum. Defense > " + _civM.TotalIntelligenceDefenseAccumulated
                            + " for " + _civM.Civilization.Name
                            ;
                    _civM.SitRepEntries.Add(new ReportEntry_Show_F5(_civ, _civM.Colonies[0], _text, _text, "", SitRepPriority.Purple));
                    Console.WriteLine("Step_4118:; Turn " + _turnNumber
                        + ": " + _text);
                    //GameLog.Core.ProductionDetails.DebugFormat(_text);

                    _text = "Step_4120:; Turn " + GameContext.Current.TurnNumber + ": "
                        + _civM.Credits.LastChange + " last change, "
                        + _newCredits + " TaxCredits, "
                        + _newDeuterium + " Deut, "
                        + _newDuranium + " Dur, "
                        + _newDilithium + " Dil, "
                        + _newIntelligenceDefense + " IDef, "
                        + _newIntelligenceAttacking + " IAtt, "
                        + "added from all _colonies to " + _civM.Civilization
                        ;
                    if (_writeDirectly) Console.WriteLine(_text);
                    //GameLog.Core.ProductionDetails.DebugFormat(_text);

                    //GameLog.Client.ProductionDetails.DebugFormat("Turn {3}: TotalIntelDefenseAccumulated = {1}, TotalIntelAccumulated = {2} for {0}",
                    //    _civM_1.Civilization.Key,
                    //    _civM_1.TotalIntelligenceDefenseAccumulated.CurrentValue,
                    //    _civM_1.TotalIntelligenceAttackingAccumulated.CurrentValue
                    //    , GameContext.Current.TurnNumber
                    //    );

                    //Get the resources available for the civilization
                    ResourceValueCollection totalResourcesAvailable = new ResourceValueCollection
                    {
                        [ResourceType.Deuterium] = _civM.Resources.Deuterium.CurrentValue,
                        [ResourceType.Dilithium] = _civM.Resources.Dilithium.CurrentValue,
                        [ResourceType.Duranium] = _civM.Resources.Duranium.CurrentValue
                    };


                    _text = "Step_4140:; Turn " + GameContext.Current.TurnNumber + ": "
                        + _civM.Credits.LastChange + " last change, "
                        + _civM.Credits.CurrentValue + " Credits, "
                        + _civM.Resources.Deuterium.CurrentValue + " Deut, "
                        + _civM.Resources.Duranium.CurrentValue + " Dur, "
                        + _civM.Resources.Dilithium.CurrentValue + " Dil, "
                        + _civM.TotalIntelligenceDefenseAccumulated + " IDef, "
                        + _civM.TotalIntelligenceAttackingAccumulated + " IAtt, "
                        + "available in TOTAL for " + _civM.Civilization
                        ;
                    if (_writeDirectly) Console.WriteLine(_text);
                    //GameLog.Core.ProductionDetails.DebugFormat(_text);

                    /* 
                        * Shuffle the _colonies so they are processed in random order.  This
                        * will help prevent the same _colonies from getting priority when
                        * the global stockpiles are low.
                        */
                    _colonies.RandomizeInPlace();

                    int _coloniesToDo = 0;
                    _coloniesToDo = _colonies.Count;



                    /* Iterate through each _colony */
                    foreach (Colony _colony in _colonies)
                    {
                        //GameEngine.LocationString(_colony.Location.ToString()) = GameEngine.LocationString(_colony.Location.ToString());

                        //foreach (var orb in _colony.OrbitalBatteries)
                        //{
                        //    if (orb.IsActive)
                        //        orb.
                        //    OnPropertyChanged("OrbitalBatteries_Active");
                        //}

                        //_colony.DeOrbitalBatteries_Active.all = 0;
                        //OnPropertyChanged("OrbitalBatteries_Active");

                        _colony.HandlePF();

                        // if morale < 90 and too much credits available, transform credits into morale compensation (on a _colony base)

                        _ = int.TryParse(_colony.Morale.ToString(), out int _morale);
                        _ = int.TryParse(_civM.TotalPopulation.ToString(), out int _pop);
                        bool higherMorale = false;
                        if (_morale < 90)
                        {
                            int _credits2morale = _colony.CreditsEmpire / _pop / 10 * _civM.AverageTechLevel;
                            if (_credits2morale > 100)
                            {
                                _colony.Morale.AdjustCurrent(+1);
                                higherMorale = true;
                            }
                            if (_credits2morale > 200)
                            {
                                _colony.Morale.AdjustCurrent(+1); // another plus 1
                                higherMorale = true;
                            }

                            if (higherMorale)
                            {


                                _text = "Step_4150:; Morale below 90 (actual " + _morale
                                    + " but enough credits available ( " + _colony.CreditsEmpire
                                    + " ) > leads to higher morale"

                                    ;

                                if (_writeDirectly) Console.WriteLine(_text);
                                GameLog.Core.InfoText.DebugFormat(_text);
                                _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_civ, _colony, _text, _text, "", SitRepPriority.Gray));

                                _colony.Morale.UpdateAndReset();
                            }

                        }

                        GameLog.Core.Production.DebugFormat("--------------------------------------------------------------");

                        _text = "Step_4160:; --------------------------------------------------------------" + _newline
                            + "Step_4160:; Turn " + GameContext.Current.TurnNumber
                            + ": " + GameEngine.LocationString(_colony.Location.ToString())
                            + "; " + _civ.Key
                            + " undone _colonies = " + _coloniesToDo
                            + ", last change, " + _civM.Credits.LastChange
                            + ", Credits = " + _civM.Credits
                            + " - Do_21_Production for Colony " + _colony.Name
                            + " (Maint. " + _civM.MaintenanceCostLastTurn  // Shipyard yes ??
                            + " )"
                            ;
                        if (_writeDirectly) Console.WriteLine(_text);
                        GameLog.Core.ProductionDetails.DebugFormat(_text);


                        _coloniesToDo -= 1;  // counting down ... do not double minus like '-= -1'

                        string prevProject = "";
                        // Checking Production

                        //See if there is actually anything to build for this _colony
                        if (!_colony.BuildSlots[0].HasProject && _colony.BuildQueue.IsEmpty())
                        {
                            //_ = _civM_1.Credits.AdjustCurrent(-10);  // 10 Credits consume for doing nothing
                            //_text =
                            //    "Turn " + GameContext.Current.TurnNumber
                            //    + ": Planetary build queue is empty: " + _colony.Name
                            //    + " (" + _civ.Name
                            //    + ") - 10 credits less..."
                            //    ;
                            //Console.WriteLine(GameEngine.LocationString(_colony.Location.ToString()) + ": " + _text);
                            //GameLog.Core.Production.DebugFormat(_text);

                            _text = string.Format(ResourceManager.GetString("SITREP_PLANETARY_BUILD_QUEUE_EMPTY"),
                                _colony.Name, GameEngine.LocationString(_colony.Location.ToString()));
                            _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_civ, _colony, _text, _text, "", SitRepPriority.Orange));
                            _text = "Step_4165:; Turn " + GameContext.Current.TurnNumber + ": " + _text;
                            if (_writeDirectly) Console.WriteLine(_text);

                            continue;
                        }

                        if (!_colony.IsProductionAutomated)
                        {
                            _colony.ClearBuildPrioritiesAndConsolidate();
                        }

                        /* We want to capture the _industry _output available at the _colony. */
                        int _industry = _colony.Industry_Net;

                        //int _shipProduction;  // reducing _industry by 1 / 6 per active _shipyard _slot (max 90%)
                        //if (_colony.Shipyard != null)
                        //{

                        //    //foreach
                        //    List<ShipyardBuildSlot> activatedBuildSlot = _colony.Shipyard.BuildSlots
                        //        .Where(o => o.IsActive).ToList();
                        //        // && !o.HasProject).FirstOrDefault(ShipyardBuildSlot_Deactivate);

                        //    foreach(var _slot in activatedBuildSlot)
                        //    {
                        //        if (_slot.Project != null) _shipProduction += (_industry / 6);
                        //    }

                        //}

                        //_industry -= _shipProduction; // fresh conquered don't have full _industry for 


                        // AI gets an advantage
                        if (!_colony.Owner.IsHuman)
                            _industry *= 2;

                        // Minors get an advantage of 4
                        if (!_colony.Owner.IsEmpire)
                            _industry *= 2;


                        string _currProject = "";

                        int _colonyBuildProject_SameTurn = 0;

                        if (_colony.BuildQueue.IsEmpty())
                        {
                            _text = string.Format(ResourceManager.GetString("SITREP_PLANETARY_BUILD_QUEUE_EMPTY"),
                                _colony.Name, GameEngine.LocationString(_colony.Location.ToString()));

                            _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_civ, _colony, _text, _text, "", SitRepPriority.Orange));

                            _text = "Step_4162:; Turn " + GameContext.Current.TurnNumber + "; " + _text;
                            if (_writeDirectly) Console.WriteLine(_text);
                            //GameLog.Core.Production.DebugFormat(_text);

                            //Colony_Step_65_Handle_Buildings in ColonyAI.cs via Do_0_Turn_Unit
                            //    if (!_colony.Owner.IsHuman && _colony.AvailableLabor > 20)
                            //    {
                            //        if (_colony.FoodReserves < 500)
                            //            _colony.BuildQueue.Add(ProductionFacilityBuildProject)
                            //}

                        }

                        //Start going through the queue
                        while ((_industry > 0) && ((!_colony.BuildQueue.IsEmpty()) || _colony.BuildSlots[0].HasProject))
                        {
                            _colonyBuildProject_SameTurn += 1;
                            //Move the top of the queue in to the build _slot
                            if (!_colony.BuildSlots[0].HasProject)
                            {
                                _colony.ProcessQueue();
                            }

                            _currProject = _colony.Name + ": " + _colony.BuildSlots[0].Project.BuildDesign.Name;
                            if (_currProject == prevProject)
                            {
                                /*//breakpoint*/
                                GameLog.Core.Production.DebugFormat("_currProject == prevProject")
                                    ;
                            }

                            if (_colonyBuildProject_SameTurn > 6)
                                break;


                            //Check to see if the _colony has reached the limit for this building
                            if (TechTreeHelper.IsBuildLimitReached(_colony, _colony.BuildSlots[0].Project.BuildDesign))
                            {
                                GameLog.Core.Production.WarnFormat("Removing {0} from queue on {1} ({2}) - Build Limit Reached", _colony.BuildSlots[0].Project.BuildDesign.Name, _colony.Name, _civ.Name);
                                _colony.BuildSlots[0].Project.Cancel();
                                break;
                            }

                            if (_colony.BuildSlots[0].Project.IsPaused) { break; }
                            //TODO: Not sure how to handle this > break

                            //string _constructionAim = _colony.BuildSlots[0].Project.BuildDesign.Name;

                            _text =
                                "Step_4210:; Turn " + GameContext.Current.TurnNumber
                                + "; " + GameEngine.LocationString(_colony.Location.ToString())
                                + "; " + _colony.Name
                                + "; " + _civ.Name
                                + "; Income TradeR= " + _colony.CreditsFromTrade
                                + "; Tax= " + _colony.TaxCredits
                                + "; last change= " + _civM.Credits.LastChange
                                + "; Deu= " + totalResourcesAvailable[ResourceType.Deuterium]
                                + "; Dur= " + totalResourcesAvailable[ResourceType.Duranium]
                                + "; Dil= " + totalResourcesAvailable[ResourceType.Dilithium]

                                + "; avail. before construct of; " + _colony.BuildSlots[0].Project.BuildDesign.Name
                                //+ " on " + _colony.Name
                                ;
                            if (_writeDirectly) Console.WriteLine(_text);
                            //GameLog.Core.Production.DebugFormat(_text);
                            //GameLog.Core.ProductionDetails.DebugFormat(_newline + "       Turn {8}: Income TradeRoute={4}, Tax={3}, Deuterium={5}, Dilithium={6}, Duranium={7} available for {0} before construction of {1} on {2}" + _newline,
                            //    _civ.Name,
                            //    _colony.BuildSlots[0].Project.BuildDesign.Name,
                            //    _colony.Name,
                            //    _colony.TaxCredits,
                            //    _colony.CreditsFromTrade,
                            //    totalResourcesAvailable[ResourceType.Deuterium],
                            //    totalResourcesAvailable[ResourceType.Dilithium],
                            //    totalResourcesAvailable[ResourceType.Duranium]
                            //    , GameContext.Current.TurnNumber
                            //    );

                            //if (_colony.BuildSlots[0].Project.BuildDesign.Name == "SUBSPACE_JAMMER" && _colony.OwnerID == 0)
                            //    /*Breakpoint*/
                            //    ;
                            //Try to finish the projects
                            if (_colony.BuildSlots[0].Project.IsRushed)
                            {
                                // Rushing a project should have no impact on the _industry of _colony (since it's all been paid for)
                                int tmpIndustry = 3 * _colony.BuildSlots[0].Project.GetCurrentIndustryCost();

                                ResourceValueCollection tmpResources = new ResourceValueCollection
                                {
                                    [ResourceType.Deuterium] = 999999,
                                    [ResourceType.Dilithium] = 999999,
                                    [ResourceType.Duranium] = 999999
                                };

                                int _creditsCosts = _colony.BuildSlots[0].Project.GetTotalCreditsCost();
                                if (_colony.Owner.IsHuman)
                                    _creditsCosts = _creditsCosts * 3 * -1;
                                else
                                    _creditsCosts = _creditsCosts * 1 * -1;

                                _ = _civM.Credits.AdjustCurrent(_creditsCosts);

                                _colony.BuildSlots[0].Project.Advance(ref tmpIndustry, tmpResources);

                                _text = /*"Step_4230:;"*/
                                    //+ " Turn " + GameContext.Current.TurnNumber
                                    //+ "; " + 
                                    GameEngine.LocationString(_colony.Location.ToString())
                                    + " " + _colony.Name
                                    + " > "
                                    + " BUY: "
                                    + _creditsCosts + " credits applied to "
                                    + _colony.BuildSlots[0].Project.BuildDesign.Name + " on "
                                    // + " ( "
                                    //+ _civ.Name + " ) "
                                    //+ _civM_1.Credits.LastChange + " last change "
                                    ;
                                if (_writeDirectly) Console.WriteLine("Step_4230:;" + _text);
                                //GameLog.Core.ProductionDetails.DebugFormat(_text);
                                _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Gray));
                            }
                            else
                            {
                                ResourceValueCollection totalResourcesBefore = totalResourcesAvailable.Clone();

                                //cheat (necessary for never ending build projects)
                                if (_industry < 10)
                                {
                                    _industry = 10;
                                }

                                // destroyes last change
                                //int _creditsCosts = 1;
                                //if (_industry > 100)
                                //    _creditsCosts = _industry / 100;
                                //_ = _civM_1.Credits.AdjustCurrent(_creditsCosts);  // each build project has small credit costs
                                //_text = GameEngine.LocationString(_colony.Location.ToString())
                                //    + " > BuildProject costs " + _creditsCosts
                                //    + " just for reducing credits..."
                                //    ;
                                //if (_writeDirectly) Console.WriteLine(_text);
                                //_civM_1.Credits.UpdateAndReset();


                                _colony.BuildSlots[0].Project.Advance(ref _industry, totalResourcesAvailable);

                                int _deuteriumUsed = totalResourcesBefore[ResourceType.Deuterium];
                                int _deuteriumavailable = totalResourcesAvailable[ResourceType.Deuterium];

                                //Figure out how what resources have been used
                                int deuteriumUsed = totalResourcesBefore[ResourceType.Deuterium] - totalResourcesAvailable[ResourceType.Deuterium];
                                int dilithiumUsed = totalResourcesBefore[ResourceType.Dilithium] - totalResourcesAvailable[ResourceType.Dilithium];
                                int duraniumUsed = totalResourcesBefore[ResourceType.Duranium] - totalResourcesAvailable[ResourceType.Duranium];

                                _text = Environment.NewLine
                                    + "Step_4250:;    Turn " + GameContext.Current.TurnNumber
                                    + ": passing=" + _colonyBuildProject_SameTurn
                                    + _industry + " _industry, "
                                    + deuteriumUsed + " deuterium, "
                                    + dilithiumUsed + " dilithium, "
                                    + duraniumUsed + " duranium applied to project "
                                    + _colony.BuildSlots[0].Project
                                    + " on " + _colony + " " + GameEngine.LocationString(_colony.Location.ToString()) + ";"
                                    + _colony.BuildSlots[0].Project.PercentComplete + " percent done"
                                    ;

                                //_newline + "   Turn {5}: passing={6}, {7} _industry, {0} deuterium, {1} dilithium, {2} duranium applied to project {3} on {4} {9}, {8} percent done" + _newline
                                //, deuteriumUsed, dilithiumUsed, duraniumUsed
                                //, _colony.BuildSlots[0].Project, _colony, GameContext.Current.TurnNumber
                                //, _colonyBuildProject_SameTurn, _industry, _colony.BuildSlots[0].Project.PercentComplete
                                //, GameEngine.LocationString(_colony.Location.ToString())
                                //);
                                //if (_writeDirectly) Console.WriteLine(_text);
                                //GameLog.Core.ProductionDetails.DebugFormat(_text);

                                if (_colony.BuildSlots[0].Project.PercentComplete < 0.01)
                                {
                                    _text = ""
                                        + GameEngine.LocationString(_colony.Location.ToString()) + " " + _colony.Name + " > "
                                        + _colony.BuildSlots[0].Project.BuildDesign.LocalizedName + " - "
                                        + _colony.BuildSlots[0].Project.PercentComplete + " done";

                                    _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_colony.Owner, _colony, _text, _text, "", SitRepPriority.Gray));
                                    Console.WriteLine("Step_4270:; Turn " + _turnNumber + ": " + _text);
                                    //_civM_1.SitRepEntries.Add(new BuildProjectStatusSitRepEntry(_colony.Owner, GameEngine.LocationString(_colony.Location.ToString()), _note, "", "", SitRepPriority.Gray));
                                }

                                _ = _civM.Resources.Deuterium.AdjustCurrent(-1 * deuteriumUsed);
                                _ = _civM.Resources.Dilithium.AdjustCurrent(-1 * dilithiumUsed);
                                _ = _civM.Resources.Duranium.AdjustCurrent(-1 * duraniumUsed);

                                if (_colonyBuildProject_SameTurn > 4)
                                {
                                    _text = GameEngine.LocationString(_colony.Location.ToString())

                                        + " ; " + _colony.Name
                                        + " ; " + _civ.Name
                                        + " forced to be finished > " + _colony.BuildSlots[0].Project.BuildDesign.Name
                                        + " > Construction of " + _colony.BuildSlots[0].Project.BuildDesign.Name
                                        ;
                                    GameLog.Core.ProductionDetails.DebugFormat(Environment.NewLine + "   Turn {3}: Construction of {0} forced to be finished on {1} ({2})" + _newline
                                       , _colony.BuildSlots[0].Project.BuildDesign.Name, _colony.Name, _civ.Name, GameContext.Current.TurnNumber);
                                    _colony.BuildSlots[0].Project.Finish();
                                    _colony.BuildSlots[0].Project = null;
                                    _colonyBuildProject_SameTurn = 0;
                                    continue;
                                }
                            }

                            if (_colony.BuildSlots[0].Project.IsCompleted)
                            {
                                GameLog.Core.ProductionDetails.DebugFormat(Environment.NewLine + "   Turn {3}: ############### FINISHED: Construction of {0} finished on {1} ({2})" + _newline
                                    , _colony.BuildSlots[0].Project.BuildDesign.Name, _colony.Name, _civ.Name, GameContext.Current.TurnNumber);
                                _colony.BuildSlots[0].Project.Finish();
                                _colony.BuildSlots[0].Project = null;
                                continue;
                            }
                            //GameLog.Core.Production.DebugFormat(string.Format("Turn {0}: Do_21_Production DONE for {1} ({2})" + _newline + "-----",
                            //    GameContext.Current.TurnNumber, _colony.Name, _civ.Name));
                            //// continue as well if not finish
                            //break;
                        }

                        if (/*!_colony.BuildSlots[0].HasProject && */_colony.BuildQueue.IsEmpty())
                        {
                            //    //_civM_1.SitRepEntries.Add(new BuildQueueEmptySitRepEntry(_civ, _colony, false));
                            //    _text = string.Format(ResourceManager.GetString("SITREP_SHIPYARD_BUILD_QUEUE_EMPTY"),
                            //        _colony.Name, GameEngine.LocationString(_colony.Location.ToString()));
                            //    //if (_writeDirectly) Console.WriteLine(_text);
                            //    //GameLog.Core.Production.DebugFormat(_text);

                            //    //? string.Format(
                            //    //    ResourceManager.GetString("SITREP_SHIPYARD_BUILD_QUEUE_EMPTY"),
                            //    //    Colony.Name, GameEngine.LocationString(_colony.Location.ToString()))
                            //    //: string.Format(
                            //    //ResourceManager.GetString("SITREP_PLANETARY_BUILD_QUEUE_EMPTY"),
                            //    //Colony.Name, GameEngine.LocationString(_colony.Location.ToString()));
                            //    _civM_1.SitRepEntries.Add(new ReportEntry_ShowColony(_civ, _colony, _text, _text, "", SitRepPriority.Orange));
                            //    //_civM_1.SitRepEntries.Add(new BuildQueueEmptySitRepEntry(_civ, _colony, false));
                        }
                        else
                        {
                            //go on 
                            GameLog.Core.ProductionDetails.DebugFormat(string.Format("Turn {0}: Do_21_Production - BuildQueue*s* not empty for {1} ({2})" + _newline + "-----",
                        GameContext.Current.TurnNumber, _colony.Name, _civ.Name));
                        }
                        // above SitRep added if _colony is finished and empty



                        GameLog.Core.ProductionDetails.DebugFormat(string.Format("Turn {0}: Do_21_Production DONE for {1} ({2})" + _newline + "-----",
                        GameContext.Current.TurnNumber, _colony.Name, _civ.Name));
                        // continue as well if not finish
                        if (_colony.Shipyard != null)
                        {
                            for (int i = 0; i < _colony.BuildSlots.Count; i++)
                            {
                                //_ = _civM_1.Credits.AdjustCurrent(-10);  // for each ship yard build _slot
                                //_text = GameEngine.LocationString(_colony.Location.ToString())
                                //    + " > Shipyard Slot costs 10 credits "
                                //    + " just for reducing credits..."
                                //    ;
                                //if (_writeDirectly) Console.WriteLine(_text);
                                //_civM_1.Credits.UpdateAndReset();  // ..does this crash the credit calculation ??

                                if (_colony.Shipyard.BuildSlots[i].IsActive && !_colony.Shipyard.BuildSlots[i].HasProject)
                                {

                                    _text = string.Format(ResourceManager.GetString("SITREP_SHIPYARD_BUILD_QUEUE_EMPTY"),
                                        _colony.Name, GameEngine.LocationString(_colony.Location.ToString()));

                                    //GameLog.Core.Production.DebugFormat(_text);
                                    _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_civ, _colony, _text, _text, "", SitRepPriority.GreenDark2));
                                    Console.WriteLine("Step_4289:; Turn " + _turnNumber + "; " + _text);
                                }
                            }
                        }
                        _text = "Step_4290:; Turn " + _turnNumber
                            + "; " + GameEngine.LocationString(_colony.Location.ToString())
                            + "; " + _colony.Name
                            + "; " + _civ.Name
                            + "; Do_21_Production done"
                            //+ "; trying ### > " + _colony.BuildSlots[0].Project.BuildDesign.Name
                            ;
                        if (_writeDirectly) Console.WriteLine(_text);
                        GameLog.Core.Production.DebugFormat(_text);

                        //_constructionAim = "";
                        continue;

                    }// end for each _civ
                }
                catch (Exception e)
                {
                    _text = "Step_4291:; Do_21_Production failed for "
                        + _civ.Name
                    //+ ", trying " + _colony.BuildSlots[0].Project.BuildDesign.Name
                    + _newline + e
                        ;
                    //if (_writeDirectly) 
                    Console.WriteLine(_text);
                    GameLog.Core.Production.Error(_text);
                }
                finally
                {
                    _ = GameContext.PopThreadContext();
                }
            }

        }
        #endregion

        #region DoShipProduction() Method
        private void Do_20_ShipProduction(GameContext _game)
        {

            /*
             * Break down production by civilization.  We want to use resources
             * from both the _colonies and the global reserves, so this is the
             * sensible way to do it.
             */

            string _newline = Environment.NewLine;
            string _text;
            bool _writeDirectly = true;

            //_ = ParallelForEach(GameContext.Current.Civilizations, _civ =>
            //  {

            foreach (Civilization _civ in GameContext.Current.Civilizations)
            {
                //if (_civ.Key == "BORG")
                //{
                //    Debugger.Break();
                //}

                GameContext.PushThreadContext(_game);

                try
                {
                    CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ.CivID];
                    //Get all _colonies with a _shipyard
                    List<Colony> _colonies = _civM.Colonies.Where(c => c.Shipyard != null).ToList();
                    /* 
                     * Shuffle the _colonies so they are processed in random order. This
                     * will help prevent the same _colonies from getting priority when
                     * the global stockpiles are low.
                     */
                    _colonies.RandomizeInPlace();

                    //Get the resources available for the civilization
                    ResourceValueCollection totalResourcesAvailable = new ResourceValueCollection
                    {
                        [ResourceType.Deuterium] = _civM.Resources.Deuterium.CurrentValue,
                        [ResourceType.Dilithium] = _civM.Resources.Dilithium.CurrentValue,
                        [ResourceType.Duranium] = _civM.Resources.Duranium.CurrentValue
                    };

                    foreach (Colony _colony in _colonies)
                    {
                        Shipyard _shipyard = _colony.Shipyard;
                        IList<BuildQueueItem> queue = _shipyard.BuildQueue;

                        //int colonyHealth = Int32.TryParse(_colony.Health.ToString(), out int _health);

                        if (!_colony.Population.IsMaximized && _colony.GrowthRate == 0) // && Int32.TryParse(_colony.Health.ToString(), out int _health) != 100)
                        {
                            _text = string.Format(ResourceManager.GetString("SITREP_GROWTH_BY_HEALTH_UNKNOWN_COLONY_TEXT"), _colony.Name, GameEngine.LocationString(_colony.Location.ToString()));
                            if (GameContext.Current.TurnNumber > 4)
                                _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_civ, _colony, _text, _text, "", SitRepPriority.Yellow));
                            //_civM_1.SitRepEntries.Add(new GrowthByHealthSitRepEntry(_civ, _colony));
                        }

                        // >Check ShipProduction


                        List<ShipyardBuildSlot> _buildSlots = _colony.Shipyard.BuildSlots.Where(s => s.IsActive && !s.OnHold).ToList();
                        foreach (ShipyardBuildSlot _slot in _buildSlots)
                        {
                            //int _ratioIndustry;

                            _text = "Step_4732:; "
                                    + GameEngine.LocationString(_colony.Location.ToString())
                                    + " " + _colony.Name
                                    + " > " + _civ.Name
                                    + " > Do_20_ShipProduction:"
                                    + " Deu= " + totalResourcesAvailable[ResourceType.Deuterium]
                                    + ", Dur= " + totalResourcesAvailable[ResourceType.Duranium]
                                    + ", Dil= " + totalResourcesAvailable[ResourceType.Dilithium]

                                    ;
                            //if (_writeDirectly) Console.WriteLine(_text);

                            //Debugger.Break();

                            // GameLog is making trouble
                            /*GameLog.Core.ShipProduction.DebugFormat("Resources available for {0} before construction of {1} on {2}: Deuterium={3}, Dilithium={4}, Duranium={5}",
                                _civ.Name,
                                _slot.Project.BuildDesign.Name,
                                _colony.Name,
                                totalResourcesAvailable[ResourceType.Deuterium],
                                totalResourcesAvailable[ResourceType.Dilithium],
                                totalResourcesAvailable[ResourceType.Duranium]);
                             */

                            int _ratioIndustryForShipProduction = 0;

                            // active 25 of total 50 = 50 %;
                            if (_colony.Facilities_Total2_Industry > 0)
                            {
                                _ratioIndustryForShipProduction = (100 * _colony.Facilities_Active2_Industry / _colony.Facilities_Total2_Industry) + 1;
                            }

                            int _output = _shipyard.GetBuildOutput(_slot.SlotID) / 100 * _ratioIndustryForShipProduction;
                            while ((_slot.HasProject || !_shipyard.BuildQueue.IsEmpty()) && (_output > 0))
                            {
                                // checking ShipProduction
                                if (!_slot.HasProject)
                                {
                                    //_slot.ProcessQueue();
                                    _shipyard.ProcessQueue();
                                }

                                if (!_slot.HasProject && _shipyard.BuildQueue.IsEmpty())
                                {
                                    string _text1 = GameEngine.LocationString(_colony.Location.ToString())  // needs a new _text here !!!!
                                          + " " + _colony.Name
                                          + " > Shipyard-Slot " + _slot.SlotID
                                          + ":  nothing to do..."
                                          //+ "  is " + _slot.Project.PercentComplete
                                          //+ " complete "
                                          ;

                                    _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_civ, _colony, _text1, _text1, "", SitRepPriority.Gray));

                                    Console.WriteLine("Step_4734:; " + _text1);
                                    //GameLog.Core.ShipProductionDetails.DebugFormat("Nothing to do for Shipyard Slot {0} on {1} ({2})",
                                    //    _slot.SlotID,
                                    //    _colony.Name,
                                    //    _civ.Name);
                                    continue;
                                }

                                ResourceValueCollection totalResourcesBefore = totalResourcesAvailable.Clone();
                                _slot.Project.Advance(ref _output, totalResourcesAvailable);

                                //Figure out how what resources have been used
                                int deuteriumUsed = totalResourcesBefore[ResourceType.Deuterium] - totalResourcesAvailable[ResourceType.Deuterium];
                                int dilithiumUsed = totalResourcesBefore[ResourceType.Dilithium] - totalResourcesAvailable[ResourceType.Dilithium];
                                int duraniumUsed = totalResourcesBefore[ResourceType.Duranium] - totalResourcesAvailable[ResourceType.Duranium];
                                _civM.Resources.Deuterium.AdjustCurrent(-1 * deuteriumUsed);
                                _civM.Resources.Dilithium.AdjustCurrent(-1 * dilithiumUsed);
                                _civM.Resources.Duranium.AdjustCurrent(-1 * duraniumUsed);

                                _civM.Deuterium_Consume += deuteriumUsed;
                                _civM.Dilithium_Consume += dilithiumUsed;
                                _civM.Duranium_Consume += duraniumUsed;

                                //_text = 
                                //if (_writeDirectly) Console.WriteLine(_text);

                                //GameLog.Core.ShipProductionDetails.DebugFormat(/*_newline + "       */"Turn {5}: {0} de, {2} du, {1} di applied on {4} ({6}) to {3} " /*+ _newline*/,
                                //    deuteriumUsed, dilithiumUsed, duraniumUsed, _slot.Project, _colony, GameContext.Current.TurnNumber, _colony.Owner);

                                //int _test = _slot.Project.ProductionCenter.GetBuildOutput(_slot.SlotID);


                                string _text2 = GameEngine.LocationString(_colony.Location.ToString())  // needs a new _text here !!!!
                                + " " + _colony.Name
                                + " > Shipyard-Slot " + _slot.SlotID
                                + " > has " + _slot.Project.ProductionCenter.GetBuildOutput(_slot.SlotID)
                                + " industry output:  " + _slot.Project.BuildDesign
                                + "  is " + _slot.Project.PercentComplete
                                + " complete - "
                                + " used: Dur=" + GameEngine.Do_x_Digit_String(3, duraniumUsed.ToString())
                                + ", Dil=" + GameEngine.Do_x_Digit_String(2, dilithiumUsed.ToString())
                                + ", Deu=" + GameEngine.Do_x_Digit_String(3, deuteriumUsed.ToString())

                                ;

                                _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_civ, _colony, _text2, _text2, "", SitRepPriority.GrayDark));

                                Console.WriteLine("Step_4736:; " + _text2 + " (SR)");

                                //if (_civ.Key == "DOMINION")
                                //{
                                //    Debugger.Break();
                                //}

                                if (_slot.Project.IsCompleted)
                                {
                                    _text = "Step_4738:; "
                                            + GameEngine.LocationString(_colony.Location.ToString())
                                            + " " + _colony.Name
                                            + " > " + _civ.Name
                                            + " > Do_20_ShipProduction > Slot= " + _slot.SlotID
                                            + " > " + _slot.Project.BuildDesign

                                            + " is finished"

                                            ;
                                    if (_writeDirectly) Console.WriteLine(_text);

                                    //GameLog.Core.ShipProductionDetails.DebugFormat("Turn {4}: {0} in Shipyard Slot {1} on {2} ({3}) is finished",
                                    //    _slot.Project.BuildDesign,
                                    //    _slot.SlotID,
                                    //    _colony.Name,
                                    //    _civ.Name
                                    //    , GameContext.Current.TurnNumber
                                    //    );
                                    _slot.Project.Finish();
                                    _slot.Project = null;
                                }
                                else
                                {
                                    //if there is a gap for DURANIUM than code would go into never ending loop without the break
                                    //break; >> break kills next Civs
                                    break;
                                    //continue;
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    _text = "Step_4739:; "
                        //+ GameEngine.LocationString(_colony.Location.ToString())
                        //+ " > " + _colony.Name
                        + " > " + _civ.Name
                        + " Do_20_ShipProduction failed for  " + _civ.Name
                        + _newline + e.Message
                        ;
                    if (_writeDirectly) Console.WriteLine(_text);

                    GameLog.Core.ShipProduction.Error(string.Format("Do_20_ShipProduction failed for {0}", _civ.Name), e);
                    Debugger.Break();
                }
                finally
                {
                    _ = GameContext.PopThreadContext();
                }
            }
            ;
            //;
        }
        #endregion

        #region DoMorale() Method
        void Do_23_Morale(GameContext _game)
        {
            ConcurrentStack<Exception> _errors = new ConcurrentStack<Exception>();
            string _text;
            bool _writeDirectly = true;
            List<int> _moraleBuildingsID = new List<int>();

            //_ = ParallelForEach(GameContext.Current.Civilizations, _civ =>
            //  {
            foreach (Civilization civ in GameContext.Current.Civilizations)
            {
                //GameContext.PushThreadContext(_game);
                try
                {
                    int _global_morale_by_buildings = 0;
                    CivilizationManager _civM = GameContext.Current.CivilizationManagers[civ.CivID];

                    /* Calculate any empire-wide morale bonuses */
                    foreach (Bonus bonus in _civM.GlobalBonuses)
                    {
                        if (bonus.BonusType == BonusType.MoraleEmpireWide)
                        {
                            _global_morale_by_buildings += bonus.Amount;
                        }
                        // EmpireWide Morale > see CivHistory
                        //_text = "EmpireWide Morale = "
                        //GameLog.Core.Production.DebugFormat(_text);
                    }

                    int _creditsLowerLimit = -5000 - (3 * _civM.TaxIncome);
                    int _incomeLowerLimit = -1000 - (2 * _civM.TaxIncome);
                    bool _creditsSitRep = false;

                    _text = "Step_5410:; Turn " + GameContext.Current.TurnNumber
                        + ": _textCreditsLastChange = "
                        + Do_x_Digit_String(5, _civM.Credits.LastChange.ToString())
                        + "  for " + _civM.Civilization.Key
                        ;
                    //Console.WriteLine(_text);

                    if (_civM.Credits.CurrentValue < _creditsLowerLimit)
                    {
                        //_global_morale_by_buildings -= 1;
                        _creditsSitRep = true;
                    }

                    if (_civM.Credits.LastChange < _incomeLowerLimit && _civM.Credits.CurrentValue < _incomeLowerLimit)
                    {
                        //_global_morale_by_buildings -= 1;
                        _creditsSitRep = true;
                    }

                    if (GameContext.Current.TurnNumber > 9 && _creditsSitRep == true)
                    {
                        if (_civM.Civilization.Key != "BORG")
                        {
                            _global_morale_by_buildings -= 1;
                            _text = "Empire: Morale decreased due to deficit of credits"
                            + ": OneTurnLimit= " + _incomeLowerLimit
                            + " (actual " + _civM.Credits.CurrentChange
                            + " )"
                            + " or by TreasuryLimit= " + _creditsLowerLimit
                            + " (actual " + _civM.Credits.CurrentValue + " )"
                            ;
                            Console.WriteLine("Step_5420:; " + _civM.Civilization.Key + ": " + _text);
                            _civM.SitRepEntries.Add(new ReportEntry_NoAction(_civM.Civilization, _text, "", "", SitRepPriority.RedYellow));
                        }
                    }

                    //if (_civM_1.Civilization.Key == "BORG")
                    //{
                    //    _civM_1.
                    //}

                    /* Iterate through each _colony. */
                    foreach (Colony _colony in _civM.Colonies)
                    {
                        /* Add the empire-wide morale adjustments. */
                        _colony.Morale.AdjustCurrent(_global_morale_by_buildings);

                        if (_colony.OriginalOwner != _colony.Owner)
                            _ = _colony.Morale.AdjustCurrent(-1); // TODO: Malus for Subjageted

                        /* Add any morale bonuses from active buildings at the _colony. */
                        int colonyBonus = (from building in _colony.Buildings
                                           where building.IsActive
                                           from bonus in building.BuildingDesign.Bonuses
                                           where bonus.BonusType == BonusType.Morale
                                           select bonus.Amount).Sum();

                        _ = _colony.Morale.AdjustCurrent(colonyBonus);

                        // slow down Morale above 120
                        if (_colony.Morale.CurrentValue > 120)
                        {
                            _ = _colony.Morale.AdjustCurrent(-1);

                            // slow * more * down Morale above 130
                            if (_colony.Morale.CurrentValue > 150)
                            {
                                _ = _colony.Morale.AdjustCurrent(-1);
                            }
                        }

                        if (_colony.Morale.CurrentValue < 70)
                        {
                            _ = _colony.Morale.AdjustCurrent(1);

                            _moraleBuildingsID = (List<int>)(from building in _colony.Buildings
                                                             where building.IsActive
                                                             from bonus in building.BuildingDesign.Bonuses
                                                             where bonus.BonusType == BonusType.Morale
                                                             select building.ObjectID).ToList()
                                               ;

                            foreach (var objID in _moraleBuildingsID)
                            {
                                var _building = GameContext.Current.Universe.Objects[objID] as Building;
                                _building.IsActive = false;

                                _text = "Step_5456:; "
                                + _building.Location
                                  + _building.Sector.Name
                                  + " > "
                                  + _building.Name
                                  + "was de-activated due to low morale level"
                                  ;
                                if (_writeDirectly) Console.WriteLine(_text);
                                _civM.SitRepEntries.Add(new ReportEntry_ShowColony(_civM.Civilization, _colony, _text, _text, "", SitRepPriority.Red));


                                //if (_building.)
                                //{

                                //}
                            }

                        }

                        if (_colony.Morale.CurrentValue < 50)
                        {
                            _ = _colony.Morale.AdjustCurrent(1);  // another 1 
                        }

                        if (_colony.Morale.CurrentValue < 25)
                        {
                            _ = _colony.Morale.AdjustCurrent(1);  // another 1 
                        }

                        /*
                         * If morale has not changed in this _colony for any reason, then we will
                         * cause the morale level to drift towards the founding civilization's
                         * base morale level.
                         */
                        if (_colony.Morale.CurrentChange == 0 && _colony.OriginalOwner.BaseMoraleLevel != 0)
                        {
                            int drift = 0;
                            Civilization originalCiv = _colony.OriginalOwner;

                            //We're below the base, so drift up to it
                            if (_colony.Morale.CurrentValue < originalCiv.BaseMoraleLevel)
                            {
                                drift = originalCiv.MoraleDriftRate;
                            }
                            //We're above the base, so drift down to it
                            else if (_colony.Morale.CurrentValue > originalCiv.BaseMoraleLevel)
                            {
                                drift = -originalCiv.MoraleDriftRate;
                            }

                            _ = _colony.Morale.AdjustCurrent(drift);
                        }

                        // Health below 50 means morale -1
                        if (_colony.Health.CurrentValue < 50)
                            _ = _colony.Morale.AdjustCurrent(-1);

                        // limited by health value
                        int moraleByHealth = (_colony.Health.CurrentValue * 2) - 10;
                        if (moraleByHealth < 30) moraleByHealth = 30;
                        if (_colony.Morale.CurrentValue > moraleByHealth)
                            _ = _colony.Morale.AdjustCurrent((_colony.Morale.CurrentValue - moraleByHealth) * -1);

                        // lowest level for AI-controlled _colonies
                        if (!_colony.Owner.IsHuman && _colony.Morale.CurrentValue < 80)
                            _colony.Morale.AdjustCurrent(80 - _colony.Morale.CurrentValue);

                        if (_civM.Civilization.Key == "BORG")
                        {
                            _colony.Morale.CurrentValue = 101;
                        }

                        _colony.Morale.UpdateAndReset();
                    }
                }
                catch (Exception e)
                {
                    _text = "Step_5480:; Exception on Do_23_Morale";
                    if (_writeDirectly) Console.WriteLine(_text);
                    GameLog.Core.General.ErrorFormat(_text);
                    _errors.Push(e);
                }
                finally
                {
                    _ = GameContext.PopThreadContext();
                }
            }
            ;
            //});

            if (!_errors.IsEmpty)
            {
                throw new AggregateException(_errors);
            }
        }
        #endregion

        #region DoTrade() Method
        void Do_22_Trade(GameContext _game)
        {
            Table popReqTable = GameContext.Current.GameTables.GameOptionTables["TradeRoutePopReq"];
            Table popModTable = GameContext.Current.GameTables.GameOptionTables["TradeRoutePopMultipliers"];

            float sourceMod = Number.ParseSingle(popModTable["Source"][0]);
            float targetMod = Number.ParseSingle(popModTable["Target"][0]);

            string _newline = Environment.NewLine;
            string _text2 = "";
            string _text;
            bool _writeDirectly = true;

            //_ = ParallelForEach(GameContext.Current.Civilizations, _civ =>
            foreach (Civilization _civ in GameContext.Current.Civilizations)
            {
                GameContext.PushThreadContext(_game);
                try
                {
                    int popForTradeRoute;
                    CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ.CivID];

                    /*
                     * See what the minimum population level is for a new trade route for the
                     * current civilization.  If one is not specified, use the default.
                     */
                    popForTradeRoute = popReqTable[_civM.Civilization.Key] != null
                        ? Number.ParseInt32(popReqTable[_civM.Civilization.Key][0])
                        : Number.ParseInt32(popReqTable[0][0]);

                    HashSet<Colony> colonies = GameContext.Current.Universe.FindOwned<Colony>(_civ);

                    /* Iterate through each _colony... */
                    foreach (Colony _colony in colonies)
                    {
                        /*
                         * For each established trade route, ensure that the target _colony is
                         * a valid choice.  If it isn't, break it.  Otherwise, calculate the
                         * revised credit total.
                         */
                        foreach (TradeRoute route in _colony.TradeRoutes)
                        {
                            if (!route.IsValidTargetColony(route.TargetColony))
                            {
                                route.TargetColony = null;
                            }
                            /* do not appear to need this as treaties are already checked some place else? */
                            //if (route.TargetColony != null && route.TargetColony.Owner != null)
                            //{
                            //    var targetCiv = route.TargetColony.Owner;
                            //    if (!GameContext.Current.AgreementMatrix.IsAgreementActive(_civ, targetCiv, ClauseType.TreatyDefensiveAlliance) &&
                            //    !GameContext.Current.AgreementMatrix.IsAgreementActive(_civ, targetCiv, ClauseType.TreatyFullAlliance) &&
                            //    !GameContext.Current.AgreementMatrix.IsAgreementActive(_civ, targetCiv, ClauseType.TreatyAffiliation) &&
                            //    !GameContext.Current.AgreementMatrix.IsAgreementActive(_civ, targetCiv, ClauseType.TreatyOpenBorders))
                            //    {
                            //        GameLog.Core.DiplomacyDetails.DebugFormat("!!! NO TRADE ROUTE because no treaty {0} vs {1}", _civ, targetCiv);
                            //        route.TargetColony = null;
                            //    }
                            //}
                            if (route.TargetColony != null)
                            {
                                int sourceIndustry = route.SourceColony.Industry_Net + 1;  // avoiding a zero
                                int targetIndustry = route.TargetColony.Industry_Net + 1;

                                route.Credits = 4 * ((int)((sourceMod * sourceIndustry) + (targetMod * targetIndustry)));  // old 10 *

                            }
                        }

                        /*
                         * Calculate how many trade routes the _colony is allowed to have.
                         * Take into consideration any routes added by building bonuses.
                         */
                        int tradeRoutes = _colony.Population.CurrentValue / popForTradeRoute;

                        tradeRoutes += _colony.Buildings
                            .Where(o => o.IsActive)
                            .SelectMany(o => o.BuildingDesign.Bonuses)
                            .Where(o => o.BonusType == BonusType.TradeRoutes)
                            .Sum(o => o.Amount);

                        /*
                         * If the _colony doesn't have as many trade routes as it should, then
                         * we need to add some more.
                         */
                        if (tradeRoutes > _colony.TradeRoutes.Count)
                        {
                            int tradeRouteDeficit = tradeRoutes - _colony.TradeRoutes.Count;
                            for (int i = 0; i < tradeRouteDeficit; i++)
                            {
                                _colony.TradeRoutes.Add(new TradeRoute(_colony));
                            }
                        }

                        /*
                         * If the _colony has too many trade routes, we need to remove some.
                         * To be generous, we sort them in order of credits generated so that
                         * we remove the least valuable routes.
                         */
                        else if (tradeRoutes < _colony.TradeRoutes.Count)
                        {
                            TradeRoute[] extraTradeRoutes = _colony.TradeRoutes
                                .OrderByDescending(o => o.Credits)
                                .SkipWhile((o, i) => i < tradeRoutes)
                                .ToArray();
                            foreach (TradeRoute extraTradeRoute in extraTradeRoutes)
                            {
                                _ = _colony.TradeRoutes.Remove(extraTradeRoute);
                            }
                        }

                        //_text = "Trade-Credits -----------------------" + _newline;
                        //if (_writeDirectly) Console.WriteLine(_text);

                        /*
                         * Iterate through the remaining trade routes and deposit the credit
                         * income into the civilization's treasury.
                         */
                        foreach (TradeRoute route in _colony.TradeRoutes)
                        {
                            _ = _colony.CreditsFromTrade.AdjustCurrent(route.Credits);
                            //GameLog.Core.TradeRoutes.DebugFormat("trade route {0}, route is assigned ={1}", route.SourceColony.Owner, route.IsAssigned);
                            if (!route.IsAssigned) // && _civM_1.SitRepEntries.Any(s=>s.Categories.ToString() == "SpecialEvent"))
                            {
                                //works   GameLog.Core.TradeRoutes.DebugFormat("trade route for {0}, credit {1}=0 should add sitRep", route.SourceColony.Owner, route.SourceColony.CreditsFromTrade.BaseValue);
                                // text: There is an unassigned trade route
                                _text = string.Format(ResourceManager.GetString("SITREP_UNASSIGNED_TRADE_ROUTE"), _colony, GameEngine.LocationString(_colony.Location.ToString()));
                                //_civM_1.SitRepEntries.Add(new UnassignedTradeRoute(route));
                                //Console.WriteLine("SR:; " + _text);
                                //if (_text != null && _text != "" && _text != " ")
                                _civM.SitRepEntries.Add(new ReportEntry_CoS(_colony.Owner, _colony.Location, _text, _text, "", SitRepPriority.Crimson));
                                //_text = "";
                            }
                            else
                            {
                                _text2 = "" /*"Step_5610:; "*/
                                + route.SourceColony.Location
                                + " " + route.SourceColony.Name
                                + " > Income " + route.Credits
                                + " Credits out of trade route to " + route.TargetColony.Name
                                + " " + route.TargetColony.Location
                                ;
                                Console.WriteLine("Step_5610:; " + _text2);

                                if (_text2 != null && _text2 != "" && _text2 != " ")
                                    _civM.SitRepEntries.Add(new ReportEntry_CoS(route.SourceColony.Owner, route.SourceColony.Location, _text2, _text2, "", SitRepPriority.Brown));

                            }
                        }
                        /*
                         * Apply all "+% Trade Income" and "+% Credits" bonuses at this _colony.
                         */
                        int tradeBonuses = (int)_colony.ActiveBuildings
                            .SelectMany(o => o.BuildingDesign.Bonuses)
                            .Where(o => (o.BonusType == BonusType.PercentTradeIncome) || (o.BonusType == BonusType.PercentCredits))
                            .Sum(o => 0.01f * o.Amount);

                        _ = _colony.CreditsFromTrade.AdjustCurrent(tradeBonuses);
                        _ = _civM.Credits.AdjustCurrent(_colony.CreditsFromTrade.CurrentValue);

                        if (tradeBonuses > 0)
                        {
                            _text = "Credits > CreditsFromTrade=" + tradeBonuses;
                            if (_writeDirectly) Console.WriteLine(_text);
                            //GameLog.Core.Production.DebugFormat(_text);
                        }

                        _colony.ResetCreditsFromTrade();
                    }

                    /* 
                     * Apply all global "+% Total Credits" bonuses for the civilization.  At present, we have now
                     * completed all adjustments to the civilization's treasury for this turnnumber.  If that changes in
                     * the future, we may need to move this operation.
                     */
                    int globalBonusAdjustment = (int)(0.01f * _civM.GlobalBonuses
                        .Where(o => o.BonusType == BonusType.PercentTotalCredits)
                        .Sum(o => o.Amount));
                    _ = _civM.Credits.AdjustCurrent(globalBonusAdjustment);

                    if (globalBonusAdjustment > 0)
                    {
                        _text = "Credits > globalBonusAdjustment=" + globalBonusAdjustment;
                        if (_writeDirectly) Console.WriteLine(_text);
                        //GameLog.Core.Production.DebugFormat(_text);
                    }


                    //theCatch:;
                }
                catch (Exception e)
                {
                    _text = "Do_22_Trade failed " + _newline + e;
                    if (_writeDirectly) Console.WriteLine(_text);
                    GameLog.Core.ProductionDetails.DebugFormat(_text);
                    //e);
                }

                finally
                {
                    _ = GameContext.PopThreadContext();
                }

            }
            ;
        }
        #endregion

        #region DoPostTurnOperations() Method
        void Do_25_PostTurnOperations(GameContext game)
        {
            string _text;
            //string _newline = Environment.NewLine;
            string _turnnumber = GameContext.Current.TurnNumber.ToString();
            //int turn = _game.TurnNumber;  // Dummy, do not remove
            //DiplomacyHelper.AcceptRejectDictionary_Clear(); do this for older turns?
            //IntelHelper.ExecuteIntelOrders(); // now update results of spy operations on host computer, steal and sabotage, remove production facilities, just before we end the turnnumber

            //GameContext.Current.CivilizationManagers[attackedCiv].Credits.AdjustCurrent(stolenCredits * -1);
            //GameContext.Current.CivilizationManagers[attackedCiv].Credits.UpdateAndReset();
            HashSet<Orbital> destroyedOrbitals = GameContext.Current.Universe.Find<Orbital>(o => o.HullStrength.IsMinimized);
            HashSet<Fleet> allFleets = GameContext.Current.Universe.Find<Fleet>(UniverseObjectType.Fleet);

            List<CivRank> CivRankList = new List<CivRank>();

            int _globalMorale = 0;

            foreach (Orbital orbital in destroyedOrbitals)
            {
                GameContext.Current.Universe.Destroy(orbital);
            }

            foreach (Fleet fleet in allFleets)
            {
                if (fleet.Ships.Count == 0)
                {
                    fleet.Order?.OnOrderCancelled();
                    GameContext.Current.Universe.Destroy(fleet);
                }
                else
                {
                    fleet.Order?.OnTurnEnding();
                }
            }


            // foreach _civM in GameContext.Current.CivilizationManagers
            foreach (CivilizationManager _civM in GameContext.Current.CivilizationManagers)
            {
                Report_SomeSectors(_civM.Civilization, _civM); // reports for _civ1: Sectors for Accumulate, SystemAttack, TargetCiv

                IEnumerable<Ship> _allCivShips = GameContext.Current.Universe.Find<Ship>(UniverseObjectType.Ship).Where(o => o.OwnerID == _civM.CivilizationID);

                string _civValueShipSummary2 = /*"(" + _civM_1.CivilizationID + "> */"LT-ShipSum2 > "; //All;" + _allCivShips.Count();
                string _civValueShipSummary1 = /*"(" + _civM_1.CivilizationID + "> */"LT-ShipSum1 > "; //All;" + _allCivShips.Count();  // more civil ships
                int _count = 0;
                int _fp = 0;
                int _fpAll = 0;

                IEnumerable<Ship> commandShips = _allCivShips.Where(o => o.ShipType == ShipType.Command);
                _count = commandShips.Count();
                if (_count > 0)
                {
                    _fp = commandShips.LastOrDefault().Fire_Power_Orbital * _count;
                    _civValueShipSummary2 += "Command " + _count + "x (FP: " + _fp + " ), "; _fpAll += _fp; // if _count = 0 don't show, there are nothing 
                }


                IEnumerable<Ship> cruiserShips = _allCivShips.Where(o => o.ShipType == ShipType.Cruiser || o.ShipType == ShipType.HeavyCruiser || o.ShipType == ShipType.StrikeCruiser);
                //_civValueShipSummary2 += ";Cru;" + _count = cruiserShips.Count();
                _count = cruiserShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = cruiserShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                _civValueShipSummary2 += "Cruiser " + _count + "x (FP: " + _fp + " )"; _fpAll += _fp; // if _count = 0 >>> show 0 


                IEnumerable<Ship> fastAttackShips = _allCivShips.Where(o => o.ShipType == ShipType.FastAttack);
                //_civValueShipSummary2 += ";Att;" + _count = fastAttackShips.Count();
                _count = fastAttackShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = fastAttackShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                _civValueShipSummary2 += ", Attack " + _count + "x (FP: " + _fp + " )"; _fpAll += _fp;

                IEnumerable<Ship> scoutShips = _allCivShips.Where(o => o.ShipType == ShipType.Scout);
                //_civValueShipSummary2 += ";Sco;" + _count = scoutShips.Count();
                _count = scoutShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = scoutShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                _civValueShipSummary2 += ", Scouts " + _count + "x (FP: " + _fp + " )"; _fpAll += _fp;

                IEnumerable<Ship> scienceShips = _allCivShips.Where(o => o.ShipType == ShipType.Science);
                //_civValueShipSummary2 += ";Sci;" + _count = scienceShips.Count();
                _count = scienceShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = scienceShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                // _civValueShipSummary1 ... first line, no semi colon 

                _text = "Science 0x (FP: 0 )";
                if (_count > 0)
                {
                    _text = "Science " + _count + "x (FP: " + _fp + " )";
                }

                _civValueShipSummary1 += _text;

                _fpAll += _fp;

                IEnumerable<Ship> spyShips = _allCivShips.Where(o => o.ShipType == ShipType.Spy);
                //_civValueShipSummary2 += ";Spy;" + _count = spyShips.Count();
                _count = spyShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = spyShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                _civValueShipSummary1 += ", Spy " + _count + "x ";// (FP: " + _fp + ")";

                IEnumerable<Ship> diplomaticShips = _allCivShips.Where(o => o.ShipType == ShipType.Diplomatic);
                //_civValueShipSummary2 += ";Dip;" + _count = diplomaticShips.Count();
                _count = diplomaticShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = diplomaticShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                _civValueShipSummary1 += ", Diplo " + _count + "x ";// (FP: " + _fp + ")";

                IEnumerable<Ship> medicalShips = _allCivShips.Where(o => o.ShipType == ShipType.Medical);
                //_civValueShipSummary2 += ";Med;" + _count = medicalShips.Count();
                _count = medicalShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = medicalShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                _civValueShipSummary1 += ", Medical " + _count + "x ";// (FP: " + _fp + ")";

                IEnumerable<Ship> transportShips = _allCivShips.Where(o => o.ShipType == ShipType.Transport);
                //_civValueShipSummary2 += ";Tra;" + _count = transportShips.Count();
                _count = transportShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = transportShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                if (_count > 0)
                {
                    _civValueShipSummary1 += ", Transport " + _count + "x ";// (FP: " + _fp + ")";
                }

                IEnumerable<Ship> constructionShips = _allCivShips.Where(o => o.ShipType == ShipType.Construction);
                //_civValueShipSummary2 += ";Con;" + _count = constructionShips.Count();
                _count = constructionShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = constructionShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                if (_count > 0)
                {
                    _civValueShipSummary1 += ", Construction " + _count + "x ";// (FP: " + _fp + ")"; 
                }

                IEnumerable<Ship> colonyShips = _allCivShips.Where(o => o.ShipType == ShipType.Colony);
                //_civValueShipSummary2 += ";Col;" + _count = colonyShips.Count();
                _count = colonyShips.Count();
                _fp = 0;
                if (_count > 0)
                {
                    _fp = colonyShips.LastOrDefault().Fire_Power_Orbital * _count;
                }
                if (_count > 0)
                {
                    _civValueShipSummary1 += ", Colony " + _count + "x ";// (FP: " + _fp + ")";
                }

                _civValueShipSummary2 += " - Ships: " + _allCivShips.Count() + " - Fire Power Total: " + _fpAll;

                _civM.SitRepEntries.Add(new ReportEntry_ShowGalaxy(_civM.Civilization, _civValueShipSummary1, "", "", SitRepPriority.Gray));
                _civM.SitRepEntries.Add(new ReportEntry_ShowGalaxy(_civM.Civilization, _civValueShipSummary2, "", "", SitRepPriority.Gray));

                _text = "Ressources > Empire stockpiles used: "
                    + "Dur= " + _civM.Duranium_Consume
                    + ", Dil= " + _civM.Dilithium_Consume
                    + ", Deu= " + _civM.Deuterium_Consume
                    ;
                _civM.SitRepEntries.Add(new ReportEntry_ShowGalaxy(_civM.Civilization, _text, "", "", SitRepPriority.Purple));

            }

            foreach (CivValue _civ_val in CivValueList)
            {
                _text = /*_newline +*/ "CivValueList: " /*+ _civ.AA_CIV_ID*/;
                //_text += _civ.CIV_KEY;
                _text += ";Pop;" + _civ_val.TOT_POP;
                _text += ";MOR;" + _civ_val.MOR;
                _text += ";Cred; " + _civ_val.CRED;
                _text += ";Maint; " + _civ_val.MAINT;

                _text += ";ID;" + _civ_val.AA_CIV_ID;
                _text += ";" + _civ_val.CIV_KEY;
                //_text += _newline + "   " + _civValueShipSummary2;
                //_text += _newline + "   " + _civValueShipSummary1;


                //if (_writeDirectly) Console.WriteLine(_text);
                //GameLog.Core.CivsAndRacesDetails.DebugFormat(_text);

            }

            //HashSet<Station> _allStations = GameContext.Current.Universe.Find<Station>(UniverseObjectType.Station);
            //foreach (Station _station in _allStations)
            //{
            //    CivilizationManager _civM_1 = GameContext.Current.CivilizationManagers[_station.OwnerID];

            //    string _text = _station.Location + " > Station " + _station.ObjectID + ": Maint. " + _station.Design.MaintenanceCost; ;
            //    _text += " > * " /*+ _station.ObjectID + " " */+ _station.Name + " *"  /*( Maint." + _station.Design.MaintenanceCost + " )"*/;
            //    _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civM_1.Civilization, _station.Location, _text, "", "", SitRepPriority.Pink));
            //}

            //foreach (Fleet _fleet in _allFleets)
            //{
            //    foreach (Ship ship in _fleet.Ships)
            //    {
            //        //if (!_fleet.Route.IsEmpty) 
            //        string _text = ship.Location + " > Ship ";
            //        string _design = ship.DesignName + "  ";
            //        while (_design.Length < 25)
            //        {
            //            _design += "_";
            //        }


            //        _text += ship.ObjectID + ": " /*+ " < " */+ _design + " - Maint. " + ship.Design.MaintenanceCost + " > * " + " " + ship.Name + "  * > ";
            //        _text += " " + _fleet.Order;
            //        if (!_fleet.Route.IsEmpty)
            //        {
            //            MapLocation _aim = _fleet.Route.Waypoints.LastOrDefault();
            //            Sector _aimSector = GameContext.Current.Universe.Map[_aim];
            //            //GameContext.Current.Universe.Find<MapLocation>().TryFindFirstItem(o => o == _aim, out Sector _aimSector);
            //            _text += " # on the way to " + _aim.ToString() + " named " + _aimSector.Name;
            //        }

            //        CivilizationManager _civM_1 = GameContext.Current.CivilizationManagers[ship.OwnerID];
            //        CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[0];  // Federation - can be changed

            //        // only own civilization
            //        _civM_1.SitRepEntries.Add(new ReportEntry_CoS(_civM_1.Civilization, ship.Location, _text, "", "", SitRepPriority.Pink));

            //        // all ships shown
            //        //_player_civM.SitRepEntries.Add(new ShipStatusSitRepEntry(_player_civM.Civilization, ship.Location, _text));
            //    } // end of each ship
            //}

            //HashSet<CivilizationManager> _civManagers = GameContext.Current.CivilizationManagers.ToHashSet();
            //List<CivRank> rankLists = new List<CivRank>();
            foreach (CivilizationManager civ in GameContext.Current.CivilizationManagers)
            {
                _ = int.TryParse(civ.Credits.ToString(), out int _cred);
                _ = int.TryParse(civ.MaintenanceCostLastTurn.ToString(), out int _maint);
                _ = int.TryParse(civ.Research.CumulativePoints.ToString(), out int _research);
                _ = int.TryParse(civ.TotalIntelligenceAttackingAccumulated.ToString(), out int _intelAttack);
                CivRankList.Add(new CivRank(civ.Civilization.Key, _cred, _maint, _research, _intelAttack));

                //);

            }


            int _r_Credits_BestValue;
            int _r_Credits_Average_5;
            int _r_Maint_BestValue;
            int _r_Maint_Average_5;
            int _r_Research_BestValue;
            int _r_Research_Average_5;
            int _r_IntelAttack_BestValue;
            int _r_IntelAttack_Average_5;

            //PrintCivRank(CivRankList);
            // Ranking Credits
            List<CivRank> r_credList = CivRankList.OrderByDescending(o => o.R_CRED).ToList();
            PrintCivRank(r_credList);
            _r_Credits_BestValue = r_credList[0].R_CRED;
            if (r_credList.Count > 6)
            {
                _r_Credits_Average_5 = r_credList[1].R_CRED  // first = [0] already know, so average of place 2 - 6
                    + r_credList[2].R_CRED
                    + r_credList[3].R_CRED
                    + r_credList[4].R_CRED
                    + r_credList[5].R_CRED
                    ;
                _r_Credits_Average_5 /= 5;
            }
            else
            {
                _r_Credits_Average_5 = 99999;
            }
            r_credList.Clear();

            // Ranking Maintenance = Military Power
            List<CivRank> r_maintList = CivRankList.OrderByDescending(o => o.R_MAINT).ToList();
            PrintCivRank(r_maintList);
            _r_Maint_BestValue = r_maintList[0].R_MAINT;
            if (r_maintList.Count > 6)
            {
                _r_Maint_Average_5 = r_maintList[1].R_MAINT  // first = [0] already know, so average of place 2 - 6
                    + r_maintList[2].R_MAINT
                    + r_maintList[3].R_MAINT
                    + r_maintList[4].R_MAINT
                    + r_maintList[5].R_MAINT
                    ;
                _r_Maint_Average_5 /= 5;
            }
            else
            {
                _r_Maint_Average_5 = 99999;
            }
            r_maintList.Clear();

            // Ranking Research Total Points
            List<CivRank> r_researchList = CivRankList.OrderByDescending(o => o.R_RESEARCH).ToList();
            PrintCivRank(r_researchList);
            _r_Research_BestValue = r_researchList[0].R_RESEARCH;
            if (r_researchList.Count > 6)
            {
                _r_Research_Average_5 = r_researchList[1].R_RESEARCH  // first = [0] already know, so average of place 2 - 6
                    + r_researchList[2].R_RESEARCH
                    + r_researchList[3].R_RESEARCH
                    + r_researchList[4].R_RESEARCH
                    + r_researchList[5].R_RESEARCH
                    ;
                _r_Research_Average_5 /= 5;
            }
            else
            {
                _r_Research_Average_5 = 99999;
            }
            r_researchList.Clear();

            // Ranking Intel Attack Power = 70% of Intel Production
            List<CivRank> r_intelAttackList = CivRankList.OrderByDescending(o => o.R_INTEL_ATTACK).ToList();
            PrintCivRank(r_intelAttackList);
            _r_IntelAttack_BestValue = r_intelAttackList[0].R_INTEL_ATTACK;
            if (r_intelAttackList.Count > 6)
            {
                _r_IntelAttack_Average_5 = r_intelAttackList[1].R_INTEL_ATTACK  // first = [0] already know, so average of place 2 - 6
                    + r_intelAttackList[2].R_INTEL_ATTACK
                    + r_intelAttackList[3].R_INTEL_ATTACK
                    + r_intelAttackList[4].R_INTEL_ATTACK
                    + r_intelAttackList[5].R_INTEL_ATTACK
                    ;
                _r_IntelAttack_Average_5 /= 5;
            }
            else
            {
                _r_IntelAttack_Average_5 = 99999;
            }
            r_intelAttackList.Clear();

            //var allCivs = GameContext.Current.Universe.Find<Fleet>(UniverseObjectType.Fleet);

            string _allRanking_Intelligence = "";
            foreach (CivilizationManager _civM in GameContext.Current.CivilizationManagers)
            {
                /*
                 * Reset the resource stockpile meters now that we have finished
                 * production for the each civilization.  This will update the
                 * last base value of the meters so that the net change this turnnumber
                 * is properly reflected.  Do the same for the credit treasury.
                 */
                _civM.Resources.UpdateAndReset();
                _civM.Credits.UpdateAndReset();

                //if (_civM_1.)

                _civM.OnTurnBeginn();
                _civM.OnTurnFinished();

                //string civID_and_Turn_Text = _civM_1.civID_and_Turn); 


                _ = int.TryParse(_civM.TotalPopulation.ToString(), out int _totalPopulation);
                _ = int.TryParse(_civM.TotalValue.ToString(), out int _totalValue);
                _ = int.TryParse(_civM.Research.CumulativePoints.ToString(), out int _totalResearch);
                _ = int.TryParse(_civM.TotalIntelligenceProduction.ToString(), out int _totalIProd);
                _ = int.TryParse(_civM.TotalIntelligenceDefenseAccumulated.ToString(), out int _totalIDef);
                _ = int.TryParse(_civM.TotalIntelligenceAttackingAccumulated.ToString(), out int _totalIAtt);

                r_credList = CivRankList.OrderByDescending(o => o.R_CRED).ToList();
                PrintCivRank(r_credList);
                int _rankingCreditsPositon = 1 + r_credList.FindIndex(o => o.CIV_KEY == _civM.Civilization.Key); // +1: 1 = Place 2

                r_maintList = CivRankList.OrderByDescending(o => o.R_MAINT).ToList();
                PrintCivRank(r_maintList);
                int _rankingMaintPositon = 1 + r_maintList.FindIndex(o => o.CIV_KEY == _civM.Civilization.Key); // +1: 1 = Place 2

                r_researchList = CivRankList.OrderByDescending(o => o.R_RESEARCH).ToList();
                PrintCivRank(r_researchList);
                int _rankingResearchPositon = 1 + r_researchList.FindIndex(o => o.CIV_KEY == _civM.Civilization.Key); // +1: 1 = Place 2

                r_intelAttackList = CivRankList.OrderByDescending(o => o.R_INTEL_ATTACK).ToList();
                PrintCivRank(r_intelAttackList);
                int _rankingIntelAttackPositon = 1 + r_intelAttackList.FindIndex(o => o.CIV_KEY == _civM.Civilization.Key); // +1: 1 = Place 2

                //CivHistory = logging civs value from turnnumber 1 (and once making curves like in BotF)

                //CivValue for comparing civs in current turnnumber
                CivValue_Add(
                    _civM.CivilizationID
                    , _civM.Civilization.Key
                    , _totalPopulation
                    , _civM.AverageMorale
                    , _totalValue
                    , _civM.Credits.CurrentValue
                    , _civM.MaintenanceCostLastTurn
                    , _totalResearch
                    , _civM.TotalIntelligenceProduction
                    , _rankingCreditsPositon
                    , _rankingMaintPositon
                    //, _rankingResearchPositon
                    //, _rankingIntelAttackPositon
                    );

                _text = "Empire"
                    //+ _civM_1.Civilization.Key
                    + ": Col>" + _civM.Colonies.Count
                    + ", Pop>" + _totalPopulation
                    + "/ Mor>" + _civM.AverageMorale
                    //+ "+" + _civM_1.Credits.CurrentChange

                    + ", Dil> " + _civM.Resources.Dilithium.CurrentValue
                    + " /" + _civM.Resources.Dilithium.LastChange
                    + ", Deu> " + _civM.Resources.Deuterium.CurrentValue
                    + " /" + _civM.Resources.Deuterium.LastChange
                    + ", Dur> " + _civM.Resources.Duranium.CurrentValue
                    + " /" + _civM.Resources.Duranium.LastChange

                    + ", Res> " + _civM.Research.CumulativePoints.LastChange
                    + ", Int> " + _civM.TotalIntelligenceProduction

                    + " , Maint. " + _civM.MaintenanceCostLastTurn
                    + ", Credits> " + _civM.Credits.CurrentValue
                    + " / " + _civM.Credits.LastChange

                    + " "
                    + " for " + _civM.Civilization.Key
                    ;


                //_civM_1.SitRepEntries.Add(new ReportOutput_Purple_CoS_SitRepEntry(_civM_1.Civilization, _civM_1.HomeSystem.Location, _text));
                _civM.SitRepEntries.Add(new ReportEntry_CoS(_civM.Civilization, _civM.HomeSystem.Location, _text, "", "", SitRepPriority.Purple));
                Console.WriteLine("Step_4111:; Turn " + _turnnumber + ": " + _text);
                //GameLog.Core.CombatDetails.DebugFormat("Step_3282: " + _text);

                foreach (Colony col in _civM.Colonies)
                {
                    _text = GameEngine.LocationString(col.Location.ToString()) //+ " " "Colony"
                                                                               //+ _civM_1.Civilization.Key
                                                                               //+ " Colony" /*+ col.Name*/
                    + ": Pop> " + GameEngine.Do_x_Digit_String(3, col.Population.ToString()) + " /G " + col.GrowthRate
                    + " /H " + GameEngine.Do_x_Digit_String(3, col.Health.ToString())
                    + " /Mor " + GameEngine.Do_x_Digit_String(3, col.Morale.ToString())

                    + ", Dil> " + GameEngine.Do_x_Digit_String(3, col.Dilithium_Net.ToString())
                    + ", Deu> " + GameEngine.Do_x_Digit_String(3, col.Deuterium_Net.ToString())
                    + ", Dur> " + GameEngine.Do_x_Digit_String(3, col.Duranium_Net.ToString())

                    + ", Res> " + GameEngine.Do_x_Digit_String(3, col.Research_Net.ToString())
                    + ", Int> " + GameEngine.Do_x_Digit_String(3, col.Intelligence_Net.ToString())

                    + ", Ind> " + GameEngine.Do_x_Digit_String(3, col.Industry_Net.ToString())
                    + ", En> " + GameEngine.Do_x_Digit_String(3, col.Energy_Net.ToString())


                    + ", Food> " + GameEngine.Do_x_Digit_String(3, col.FoodReserves.ToString())
                    + " / " + GameEngine.Do_x_Digit_String(3, col.FoodReserves.LastChange.ToString())

                    + "  for " + col.Name
                    ;

                    _civM.SitRepEntries.Add(new ReportEntry_CoS(_civM.Civilization, col.Location, _text, "", "", SitRepPriority.Brown));
                    Console.WriteLine("Step_4112:; Turn " + _turnnumber + " > " + _text);
                    //GameLog.Core.CombatDetails.DebugFormat("Step_4112: " + _text);
                }

                foreach (Bonus bonus in _civM.GlobalBonuses)
                {
                    if (bonus.BonusType == BonusType.MoraleEmpireWide)
                    {
                        _globalMorale += bonus.Amount;
                    }
                    // EmpireWide Morale > see CivHistory
                    //_text = "EmpireWide Morale = "
                    //GameLog.Core.Production.DebugFormat(_text);
                }

                _civM.ZZ_AddCivHist(_civM.CivilizationID
                    , _civM.Civilization.Key

                    , _civM.Credits.CurrentValue
                    , _civM.Credits.LastChange
                    , _civM.MaintenanceCostLastTurn
                    , _civM.Colonies.Count
                    , _totalPopulation
                    , _civM.AverageMorale
                    , _globalMorale
                    , _civM.Resources.Dilithium.CurrentValue
                    , _civM.Resources.Deuterium.CurrentValue
                    , _civM.Resources.Duranium.CurrentValue
                    , _totalValue
                    , _totalResearch
                    , _civM.TotalIntelligenceProduction
                    , _totalIDef
                    , _totalIAtt
                    , _rankingCreditsPositon
                    , _rankingMaintPositon
                    , _rankingResearchPositon
                    , _rankingIntelAttackPositon

                    //, _civM_1.MaintenanceCostLastTurn
                    //, _civM_1.MaintenanceCostLastTurn
                    //, _civM_1.MaintenanceCostLastTurn

                    //, _civM_1.SitRepEntries.ToString()
                    );

                //string _owner = "";
                //if (_civM_1.HomeSystem.Owner != null)
                //{
                //    _owner += _owner; // dummy - do not remove
                //    _owner = _civM_1.HomeSystem.Owner.Key;
                //}

                // works - just for DEBUG  // optimized for CSV-Export (CopyPaste)

                //GameLog.Core.CivsAndRacesDetails.DebugFormat(_newline + "   Turn {0};Col:;{1};Pop:;{2};Morale:;{3};IntelProd;{9};IDef;{11};IAtt;{12};Maint;{10};
                //Credits;{4};Change;{5};Research;{6};Dil;{14};Deut;{15};Dur;{16};{7};for;{8};{13};Owner;{17}" + _newline

                _text =
                      //_newline + "   " + 
                      "Turn:," + GameContext.Current.TurnNumber

                    + ",Research," + _civM.Research.CumulativePoints

                    + ",IntelProd," + _civM.TotalIntelligenceProduction

                    + ",IDef," + _civM.TotalIntelligenceDefenseAccumulated
                    + ",IAtt," + _civM.TotalIntelligenceAttackingAccumulated

                    + ",Dil," + _civM.Resources.Dilithium.CurrentValue
                    + ",Deut," + _civM.Resources.Deuterium.CurrentValue
                    + ",Dur," + _civM.Resources.Duranium.CurrentValue
                    + ",Morale:," + _civM.AverageMorale
                    + ",MoraleGlobal:," + _globalMorale
                    + ",Col:, " + _civM.Colonies.Count
                    + ",Pop:, " + _civM.TotalPopulation

                    + ",Credits, " + _civM.Credits.CurrentValue
                    //+ ",Change," + _civM_1.Credits.CurrentChange  // always 0
                    + ",LT, " + _civM.Credits.LastChange
                    + ",Maint, " + _civM.MaintenanceCostLastTurn

                    + ",for," /*+ _civM_1.Civilization.CivilizationType + ","*/
                    + "," + _civM.Civilization.Key
                    + "," + _civM.CivilizationID
                    //+ _newline
                    ;

                // set back to zero
                _globalMorale = 0;

                Console.WriteLine("Step_3282:; Turn " + _turnnumber + ": " + _text);
                //GameLog.Core.CivsAndRacesDetails.DebugFormat(_text);

                PrintCivRank(CivRankList);
                _text = "Ranking: Credits > " + _civM.Civilization.Name
                    + " = * " + _rankingCreditsPositon
                    + " * = " + _civM.Credits
                    + "  -  Rivals: " + _r_Credits_Average_5
                    + "  -  Best: " + _r_Credits_BestValue

                    ;
                Console.WriteLine("Step_3582:; Turn " + _turnnumber + ": " + _text);
                //GameLog.Core.CombatDetails.DebugFormat("Step_3582: " + _text);

                // due to AI has Credit Advantage, no Ranking for Credits reported
                //_civM_1.SitRepEntries.Add(new Report_NoAction(_civM_1.Civilization, _text, "", "", SitRepPriority.Aqua));

                _text = "Ranking: Maint. > " + _civM.Civilization.Name
                    + " = * " + _rankingMaintPositon
                    + " * = " + _civM.MaintenanceCostLastTurn
                    + "  -  Rivals: " + _r_Maint_Average_5
                    + "  -  Best: " + _r_Maint_BestValue

                    ;


                _civM.SitRepEntries.Add(new ReportEntry_NoAction(_civM.Civilization, _text, "", "", SitRepPriority.GreenDark)); // Maint. Ranking
                Console.WriteLine("Step_3682:; Turn " + _turnnumber + ": " + _text);
                //GameLog.Core.CombatDetails.DebugFormat("Step_3682: " + _text);


                _text = "Ranking: Research > " + _civM.Civilization.Name
                    + " = * " + _rankingResearchPositon
                    + " * = " + _civM.Research.CumulativePoints
                    + "  -  Rivals: " + _r_Research_Average_5
                    + "  -  Best: " + _r_Research_BestValue

                    ;


                _civM.SitRepEntries.Add(new ReportEntry_NoAction(_civM.Civilization, _text, "", "", SitRepPriority.GreenDark)); // Research Ranking
                Console.WriteLine("Step_3782:; Turn " + _turnnumber + ": " + _text);
                //GameLog.Core.CombatDetails.DebugFormat("Step_3782:; " + _text);

                _text = "Ranking: Intelligence > " + _civM.Civilization.Name
                    + " = * " + _rankingIntelAttackPositon
                    + " * = " + _civM.TotalIntelligenceAttackingAccumulated
                    + "  -  Rivals: " + _r_IntelAttack_Average_5
                    + "  -  Best: " + _r_IntelAttack_BestValue

                    ;
                Console.WriteLine("Step_3882:; Turn " + _turnnumber + ": " + _text);
                _allRanking_Intelligence += Environment.NewLine + _text;
                //GameLog.Core.CombatDetails.DebugFormat("Step_3882: " + _text);

                _civM.SitRepEntries.Add(new ReportEntry_NoAction(_civM.Civilization, _text, "", "", SitRepPriority.GreenDark)); // Intel Ranking
            }
            Console.WriteLine("Step_3883:; begin of _allRanking_Intelligence"
                + Environment.NewLine + _allRanking_Intelligence
                + Environment.NewLine + "end of _allRanking_Intelligence");


            //        foreach (CivilizationManager _civM_1 in GameContext.Current.CivilizationManagers)
            //        {
            //            _text = "Ranking: You"
            //+ _civM_1._civHist_List.
            //;
            //            _civM_1.SitRepEntries.Add(new Report_NoAction(_civM_1.Civilization, _text, "", "", SitRepPriority.BlueDark));
            //        }
            CivRankList.Clear();

            //HashSet<Station> _allStations = GameContext.Current.Universe.Find<Station>(UniverseObjectType.Station);
            //foreach (Station _station in _allStations)
            //{
            //    CivilizationManager _civM = GameContext.Current.CivilizationManagers[_station.OwnerID];

            //    _text = GameEngine.LocationString(_station.Location.ToString()) + " > Station " + _station.ObjectID
            //        + ": " + _station.Design
            //        + " ___ - Maint. " + _station.Design.MaintenanceCost
            //        + " > * " /*+ _station.ObjectID + " " */+ _station.Name
            //        + " *"  /*( Maint." + _station.Design.MaintenanceCost + " )"*/
            //        + " > since Turn " + _station.TurnCreated /*+ " )"*/
            //        ;
            //    Console.WriteLine("Step_3482:; " + _text);
            //    //GameLog.Core.CombatDetails.DebugFormat("Step_3282: " + _text);

            //    _civM.SitRepEntries.Add(new ReportEntry_CoS(_civM.Civilization, _station.Location, _text, "", "", SitRepPriority.Pink));
            //}

            //foreach (Fleet _fleet in allFleets)
            //{
            //    foreach (Ship ship in _fleet.Ships)
            //    {
            //        //if (!_fleet.Route.IsEmpty) 
            //        _text = GameEngine.LocationString(ship.Location.ToString()) + " > Ship ";
            //        string _design = ship.DesignName + "  ";
            //        while (_design.Length < 28)
            //        {
            //            _design += "_";
            //        }


            //        _text += GameEngine.Do_x_Digit_String( 5, (ship.ObjectID.ToString()) + ": " /*+ " < " */+ _design + " - Maint. " + ship.Design.MaintenanceCost + " > * " + " " + ship.Name + "  * > ";
            //        _text += " " + _fleet.Order;
            //        if (!_fleet.Route.IsEmpty)
            //        {
            //            MapLocation _aim = _fleet.Route.Waypoints.LastOrDefault();
            //            Sector _aimSector = GameContext.Current.Universe.Map[_aim];
            //            _fleet.Order = FleetOrders_All.TravelOrder.Create();
            //            //GameContext.Current.Universe.Find<MapLocation>().TryFindFirstItem(o => o == _aim, out Sector _aimSector);
            //            _text += " # going to " + _aim.ToString() + " named " + _aimSector.Name/* + " (PostTurnOps)"*/;
            //        }

            //        // is here something to do ? 2024-12-29

            //        //if (_fleet.Route.IsEmpty)
            //        //{
            //        //    if (_fleet.Order == FleetOrders_All.EngageOrder)
            //        //    {
            //        //        _fleet.SetOrder(FleetOrders_All.IdleOrder);
            //        //    }
            //        //}

            //        CivilizationManager _civM = GameContext.Current.CivilizationManagers[ship.OwnerID];
            //        CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[0];  // Federation - can be changed

            //        // only own civilization
            //        Console.WriteLine("Step_3583:; Turn " + GameContext.Current.TurnNumber + " > " + _text);
            //        //GameLog.Core.CombatDetails.DebugFormat("Step_3282: " + _text);

            //        _civM.SitRepEntries.Add(new ReportEntry_CoS(_civM.Civilization, ship.Location, _text, "", "", SitRepPriority.Pink));

            //        // all ships shown
            //        //_player_civM.SitRepEntries.Add(new ShipStatusSitRepEntry(_player_civM.Civilization, ship.Location, _rep));
            //    } // end of each ship
            //}

            GameContext.Current.TurnNumber++;
            //_tn = GameContext.Current.TurnNumber;
        }

        //private void PrintCivRank(List<CivRank> civRankList)
        //{
        //    throw new NotImplementedException();
        //}

        private void PrintCivRank(List<CivRank> list)
        {
            _ = list.Count.ToString(); // dummy
                                       // not necassary at the moment
                                       //Console.WriteLine(_newline);
                                       //foreach (var _item in list)
                                       //{
                                       //    //    _text = "CivRankList;"
                                       //    //        + _item.CIV_KEY
                                       //    //        + ";" + _item.R_CRED
                                       //    //        + ";" + _item.R_MAINT
                                       //    //        + ";" + _item.R_RESEARCH
                                       //    //        + ";" + _item.R_INTEL_ATTACK
                                       //    //        ;
                                       //    //    if (_writeDirectly) Console.WriteLine(_text);

            //}
        }
        #endregion

        #region DoAIPlayers() Method ... called from SupremacyService.cs
        public void DoAIPlayers(object _gameContext, List<Civilization> _autoTurnCiv)
        {

            string _text;
            string _newline = Environment.NewLine;
            bool _writeDirectly = true;

            ConcurrentStack<Exception> _errors = new ConcurrentStack<Exception>();
            if (!(_gameContext is GameContext _game))
            {
                throw new ArgumentException("_gameContext must be a valid GameContext instance");
            }


            GameContext.PushThreadContext(_game);

            try
            {
                foreach (var _civ in _game.Civilizations)
                {
                    _text = Environment.NewLine + "Step_9773:; >>>>>>>>>>>  DoAIPlayers for " + _civ.Key + "   " + DateTime.Now
                        + "  called from > SupremacyService.cs";
                    if (_writeDirectly) Console.WriteLine(_text);
                    //GameLog.Core.General.Error(e);

                    GameContext.PushThreadContext(_game);

                    CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ.CivID];

                    //if (_civ.IsHuman)
                    //{
                    //    Debugger.Break();
                    //}


                    //try
                    //{
                    if (_civ.IsHuman && _autoTurnCiv.Count > 0 && !_autoTurnCiv.Contains(_civ))
                    {
                        //continue; //return;
                        _text = "Step_9789:; #### AI-Ship Production as well for human player for TEST-Purpose";
                        if (_writeDirectly) Console.WriteLine(_text);
                    }

                    //CivilizationManager _civM = GameContext.Current.CivilizationManagers[_civ];
                    _civM.DesiredBorders = PlayerAI.CreateDesiredBorders(_civ);

                    //if (_civ.Key == "BORG")
                    //{
                    //    Debugger.Break();
                    //}


                    try
                    {
                        _text = "Step_9781:; " + DateTime.Now + " > next > DiplomatAI.Do_0_Turn_Unit(_civ);";
                        if (_writeDirectly) Console.WriteLine(_text);
                        DiplomatAI.DoTurn(_civ);
                    }
                    catch (Exception e)
                    {
                        _text = "Step_9782:; #### problem at DiplomatAI.Do_0_Turn_Unit" + _newline + e.ToString();
                        if (_writeDirectly) Console.WriteLine(_text);
                        GameLog.Core.General.Error(e);

                        Debugger.Break();
                    }




                    try // ColonyAI.Do_0_Turn_Unit(_civ);
                    {
                        if (DiplomacyHelper.IsIndependent(_civ))
                        {
                            _text = "Step_9785:; " + DateTime.Now + " > next > ColonyAI.Do_0_Turn_Unit(_civ);";
                            if (_writeDirectly) Console.WriteLine(_text);
                            ColonyAI.DoTurn(_civ);
                        }
                    }
                    catch (Exception e)
                    {
                        _text = "Step_9786:; #### problem at DoAIPlayers" + _newline + e.ToString();
                        if (_writeDirectly) Console.WriteLine(_text);
                        GameLog.Core.General.Error(e);

                        Debugger.Break();
                    }

                    try // PlayerAI.Do_0_Turn_Unit(_civ);
                    {
                        if (DiplomacyHelper.IsIndependent(_civ))
                        {
                            _text = "Step_9783:; " + DateTime.Now + " > next > ColonyAI.Do_0_Turn_Unit(_civ);";
                            if (_writeDirectly) Console.WriteLine(_text);


                            PlayerAI.DoTurn(_civ);
                        }
                    }
                    catch (Exception e)
                    {
                        _text = "Step_9784:; #### problem at DoAIPlayers" + _newline + e.ToString();
                        if (_writeDirectly) Console.WriteLine(_text);
                        GameLog.Core.General.Error(e);

                        Debugger.Break();
                    }

                    try // UnitAI.Do_0_Turn_Unit(_civ);
                    {
                        if (DiplomacyHelper.IsIndependent(_civ))
                        {
                            _text = "Step_9785:; " + DateTime.Now + " > next > ColonyAI.Do_0_Turn_Unit(_civ) for " + _civ;
                            if (_writeDirectly)
                                Console.WriteLine(_text);

                            if (_civ.IsHuman)
                            {
                                //Debugger.Break();
                            }

                            UnitAI.Do_0_Turn_Unit(_civ);
                        }
                    }
                    catch (Exception e)
                    {
                        _text = "Step_9786:; #### problem at DoAIPlayers" + _newline + e.ToString();
                        //if (_writeDirectly) 
                        Console.WriteLine(_text);
                        GameLog.Core.General.Error(e);

                        Debugger.Break();
                    }

                    //}
                    //catch (Exception e)
                    //{
                    //    _text = "Step_9777:; #### problem at DoAIPlayers" + _newline + e.ToString();
                    //    if (_writeDirectly) Console.WriteLine(_text);
                    //    _errors.Push(e);
                    ////    }
                    ////        finally
                    ////{
                    ////    _ = GameContext.PopThreadContext();
                    ////}

                }
            }


            catch (Exception e)
            {
                _text = "Step_9793:; #### problem at DoAIPlayers" + _newline + e.ToString();
                if (_writeDirectly) Console.WriteLine(_text);
                GameLog.Core.General.Error(e);

                Debugger.Break();
                //}
            }
            finally
            {
                _ = GameContext.PopThreadContext();

                //PlaySound(".\\Resources\\SoundFX\\sound002.wav");


                if (!_errors.IsEmpty)
                {
                    _text = "Step_5489:; Errors not empty ";
                    if (_writeDirectly) Console.WriteLine(_text);
                    //GameLog.Core.CombatDetails.DebugFormat(_text);
                    //
                    Debugger.Break();
                    //throw new AggregateException(_errors);
                }
            }
        }

        private void PlaySound(string _file)
        {
            //string 
            _file = Path.Combine(Environment.CurrentDirectory, ResourceManager.GetResourcePath(_file));
            if (File.Exists(_file))
            {
                SoundPlayer _soundPlayer_System = new SoundPlayer(_file);
                _soundPlayer_System.Play();
            }
            else
            {
                String _text = "Step_5479:; " + DateTime.Now + " > file not found > " + _file;
                Console.WriteLine(_text);
                Debugger.Break();
            }
        }

        // here not possible ?  
        //public void SoundPlay(string _file)
        //{
        //    _soundPlayer = new Supremacy.Client.Audio.SoundPlayer(_file);
        //    {
        //        if (File.Exists(_file))
        //        {
        //            SoundPlayer.pl(_file);
        //        }
        //    }
        //}
        #endregion



        #region OnCombatOccurring() Method
        /// <summary>
        /// Raises the <see cref="CombatOccurring"/> event.
        /// </summary>
        /// <param name="_combat">The _combat _assets.</param>
        private void OnCombatOccurring(List<CombatAssets> _combat)
        {
            if (_combat == null)
            {
                throw new ArgumentNullException("_combat");
            }

            bool _writeDirectly = true;
            //int _ships_count = 0;

            string _text = LocationString(_combat[0].Location.ToString()) + " > Red Alert";
            for (int i = 0; i < _combat.Count(); i++)
            {

                CivilizationManager _civM = GameContext.Current.CivilizationManagers[_combat[i].OwnerID];
                _text += " > " + _civM.Civilization.Key + " = ";

                int _ships_count = 0;

                if (_combat[i].Ships_Combat != null) { _ships_count += _combat[i].Ships_Combat.Count; }
                if (_combat[i].Ships_NonCombat != null) { _ships_count += _combat[i].Ships_NonCombat.Count; }
                if (_combat[i].Ships_Assimilated != null) { _ships_count += _combat[i].Ships_Assimilated.Count; }

                _text += _ships_count + " ship";
                if (_ships_count > 1)
                    _text += ResourceManager.GetString("PLURAL_S"); // plural s


                if (_combat[i].Station != null)
                {
                    _text += " + 1 Station";
                }
                ;
            }

            // second loop to inform any party 
            for (int i = 0; i < _combat.Count(); i++)
            {
                GameContext.Current.CivilizationManagers[_combat[i].OwnerID].SitRepEntries.Add(
                    new ReportEntry_CoS(_combat[i].Owner, _combat[i].Location, _text, "", "", SitRepPriority.RedYellow));
            }

            _text = "Step_0876:; > cEngine > " + _text;
            if (_writeDirectly) Console.WriteLine(_text);

            CombatOccurring?.Invoke(_combat);
            //if (_writeDirectly) Console.WriteLine(_text);


        }
        #endregion

        #region OnInvasionOccurring() Method
        /// <summary>
        /// 
        /// Raises the <see cref="InvasionOccurring"/> event.
        /// </summary>
        /// <param name="invasionArena">The invasion arena.</param>
        private void OnInvasionOccurring(InvasionArena invasionArena)
        {
            if (invasionArena == null)
            {
                throw new ArgumentNullException("invasionArena");
            }

            InvasionOccurring?.Invoke(invasionArena);
        }
        #endregion

        #region NotifyCombatFinished() Method
        /// <summary>
        /// Resets the _combat wait handle.
        /// </summary>
        public void NotifyCombatFinished()
        {
            _ = CombatReset.Set();
            Console.WriteLine("Step_3156:; " + DateTime.Now + " > NotifyCombatFinished is done...");
        }
        #endregion



        private static ParallelLoopResult ParallelForEach<TSource>(
            [NotNull] IEnumerable<TSource> source,
            [NotNull] Action<TSource> body)
        {
            return Parallel.ForEach(
                source,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount * 4 },
                body);
        }

        public void CivValue_Add(int civID, string civKey, int TotPop, int Mor, int TotVal, int cred, int maint, int TotRes, int IProd, int r_cred, int r_maint)
        {
            CivValue civValueNew = new CivValue(
                civID
                , civKey
                , TotPop
                , Mor
                , TotVal
                , cred
                , maint
                , TotRes
                , IProd
                , r_cred
                , r_maint
                );
            CivValueList.Add(civValueNew);
        }

        public void CivRank_Add(/*int civID, */string civKey/*, int TotPop, int Mor, int TotVal, int cred, int TotRes, int IProd*/, int r_cred, int r_maint, int r_research, int r_intel_attack)
        {
            CivRank civRankNew = new CivRank(
                //civID
                //, 
                civKey
                //, TotPop
                //, Mor
                //, TotVal
                //, cred
                , r_cred
                , r_maint
                , r_research
                , r_intel_attack
                //, TotRes
                //, IProd

                );
            CivRankList.Add(civRankNew);
        }

        public static string DummyCodeComment(string _v) // string = orientated left
        {
            return _v;
        }

        //public static string DummyText(string _v) // string = orientated left
        //{
        //    return _v;
        //}

        public static string Do_x_String(int _how_many, string _v) // string = orientated left
        {
            //string _out_text = _v.ToString();
            while (_v.Length < _how_many)
            {
                _v = _v + " ";
            }
            return _v;
        }

        public static bool IsCivM_Human_Player(CivilizationManager _civM) // string = orientated left
        {
            if (_civM.Civilization.IsHuman)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public static void Write_Console(string text)
        {
            Console.WriteLine(text);
        }

        public static string Do_x_Digit_String(int _how_many, string _v) // digit = orientated right
        {
            while (_v.Length < _how_many)
            {
                _v = " " + _v;
            }
            return _v;
        }

        public static CivilizationManager Get_civM(Civilization civ, out CivilizationManager civM)
        {

            //CivilizationManager 
            civM = GameContext.Current.CivilizationManagers[civ.CivID];
            return civM;
        }


        public static string Report_Assault_Values(CivilizationManager _civM)
        {
            string _newline = Environment.NewLine;

            string _text = _newline + "Step_7655:; " + _civM.Civilization.Key
                    //+ "-Ships-Overview ( Available / Needed / Ordered ) for "
                    + _newline + "_civM.Assault_A_Info= " + _civM.Assault_A_Info
                    //+ _newline + "_civM.Assault_A_TargetCiv= " + _civM.Assault_A_TargetCiv
                    //+ _newline + "_civM.Assault_Location= " + _civM.Assault_Location
                    + _newline + "_civM.Assault_Value_Defense_and_Distance= " + _civM.Assault_Value_Defense_and_Distance
                    + _newline + "_civM.Assault_DefenseValue= " + _civM.Assault_DefenseValue
                    //+ _newline + "_civM.Assault_Attack_Value_at_Accumulate= " + _civM.Assault_Attack_Value_at_Accumulate
                    + _newline + "_civM.Assault_Attack_Value_GroundCombat= " + _civM.Assault_Attack_Value_GroundCombat
                    + _newline + "_civM.Assault_Accumulate_Location_1= " + _civM.Assault_Accumulate_Location_1

                    //+ _newline + "_civM.Assault_Accumulate_Location_1= " + _civM.Assault_Accumulate_Location_1


                    ;

            if (true)
            {
                //Console.WriteLine(_text);
            }

            if (_civM.Civilization.IsHuman)
            {
                Console.WriteLine(_text);
                //Debugger.Break();  // Check all ships > Available / Needed / Ordered
                //Console.WriteLine(_text);
            }
            return _text;
        }

        public static string LocationString(string _in_text)//, out string _out_text) // changes 1 numeric to 2 numeric
        {
            string _out_text = _in_text/*.ToString()*/;

            string aT = "";
            string bT = "";


            if (_out_text.Length != 8)
            {
                int intComma = _out_text.IndexOf(',');
                aT = _out_text.Substring(1, intComma - 1);
                bT = _out_text.Substring(intComma + 2, 2);

                if (aT.Length == 1) aT = " " + aT;

                bT = bT.Replace(")", "");
                if (bT.Length == 1)
                    bT = " " + bT;

                _out_text = "(" + aT + ", " + bT + ")";
            }

            return _out_text;
        }



        public static string BoolString_x5(string _in_text)//, out string _out_text) // changes 1 numeric to 2 numeric
        {
            if (_in_text == "True") { _in_text = " True"; }

            return _in_text;
        }
        private static readonly Random getrandom = new Random();
        public static int GetRandomNumber(int min, int max)
        {
            lock (getrandom) // synchronize
            {
                return getrandom.Next(min, max);
            }
        }



        public static string GetTimeString()
        {
            var time = DateTime.Now;
            string Year = time.Year.ToString(); Year = CheckDateString(Year);
            string Month = time.Month.ToString(); Month = CheckDateString(Month);
            string Day = time.Day.ToString(); Day = CheckDateString(Day);
            string Hour = time.Hour.ToString(); Hour = CheckDateString(Hour);
            string Minute = time.Minute.ToString(); Minute = CheckDateString(Minute);
            string Second = time.Second.ToString(); Second = CheckDateString(Second);
            return "Output_" + Year + "_" + Month + "_" + Day + "_at_" + Hour + "_" + Minute + "_" + Second;
        }

        public static string CheckDateString(string _string)
        {
            if (_string.Length == 1)
                _string = "0" + _string;

            return _string;
        }
    }
}

/// <summary>
/// Defines the turnnumber processing phases used by the _game engine.
/// </summary>
public enum TurnPhase : byte
{
    WaitOnPlayers = 0,
    PreTurnOperations,
    Sabotage,
    // SpyOperations,
    ResetObjects,
    FleetMovement,
    Combat,
    PopulationGrowth,
    Research,
    Scrapping,
    Maintenance,
    ShipProduction,
    Production,
    Trade,
    // Intelligence,
    Morale,
    MapUpdates,
    PostTurnOperations,
    SendUpdates,
    Diplomacy,
    WaitOnAIPlayers
}

/// <summary>
/// Delegate used for event handlers related to changes in the current turnnumber phase.
/// </summary>
public delegate void TurnPhaseEventHandler(TurnPhase phase);

/// <summary>
/// Delegate used for event handlers related to the initiation of combat.
/// </summary>
public delegate void CombatEventHandler(List<CombatAssets> assets);

/// <summary>
/// Delegate used for event handlers related to the initiation of system _invasions.
/// </summary>
public delegate void InvasionEventHandler(InvasionArena invasionArena);

