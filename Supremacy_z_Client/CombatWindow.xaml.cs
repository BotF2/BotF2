// File:CombatWindow.xaml.cs
//
// Copyright (c) 2007 Mike Strobel
//
// This source code is subject to the terms of the Microsoft Reciprocal License (Ms-RL).
// For details, see <http://www.opensource.org/licenses/ms-rl.html>.
//
// All other rights reserved.

using Microsoft.Practices.Composite.Events;
using Microsoft.Practices.Composite.Presentation.Events;
using Microsoft.Practices.ServiceLocation;
using Supremacy.Client.Commands;
using Supremacy.Client.Context;
using Supremacy.Client.Events;
using Supremacy.Combat;
using Supremacy.Entities;
using Supremacy.Game;
using Supremacy.Resources;
using Supremacy.Types;
using Supremacy.Universe;
using Supremacy.Utility;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
//using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Supremacy.Client
{
    /// <summary>
    /// Interaction logic for CombatWindow.xaml
    /// </summary>

    public partial class CombatWindow
    {
        private CombatUpdate _update;
        private CombatAssets _Assets_player;
        //private CombatAssets _Assets_others;
        private readonly IAppContext _appContext;
        private List<Civilization> _otherCivs; // this collection populates UI with 'other' civilizations found in the sector
        private List<Civilization> _friendlyCivs;
        // players civ and fight along side civs if any    
        //#pragma warning disable IDE0052 // Remove unread private members
        //private List<Civilization> OtherCivs = new List<Civilization> { }; // just a dummy to avoid: Error: 40 : BindingExpression path error:
        //private List<Civilization> FriendlyCivs = new List<Civilization> { }; // just a dummy to avoid: Error: 40 : BindingExpression path error:  
        //#pragma warning restore IDE0052 // Remove unread private members
        private readonly Civilization _onlyFireIfFiredApp_1;
        private readonly Civilization _onlyFireIfFiredApp_2;
        private Civilization _targeted_civ_1;
        private Civilization _targeted_civ_2;


        //private readonly IMusicPlayer _musicPlayer;
        //private readonly ISoundPlayer _soundPlayer;

        //[NonSerialized]
        //private string _text_combatWindow;
        //private string _newline = Environment.NewLine;
        //private int _otherFirePower;

        public List<Civilization> FriendlyCivs { get; private set; }
        public List<Civilization> OtherCivs { get; private set; }

        public Civilization Targeted1Civ { get; private set; }
        public Civilization Targeted2Civ { get; private set; }

        public CombatWindow()
        {
            InitializeComponent();

            //_targeted_civ_1 = null;
            //_targeted_civ_2 = null;

            _appContext = ServiceLocator.Current.GetInstance<IAppContext>();
            _ = ClientEvents.CombatUpdateReceived.Subscribe(OnCombatUpdateReceived, ThreadOption.UIThread);
            DataTemplate itemTemplate = TryFindResource("AssetsTreeItemTemplate") as DataTemplate;

            FriendlyStationItem.HeaderTemplate = itemTemplate;
            FriendlyCombatantItems.ItemTemplate = itemTemplate;
            FriendlyNonCombatantItems.ItemTemplate = itemTemplate;
            FriendlyDestroyedItems.ItemTemplate = itemTemplate;
            FriendlyAssimilatedItems.ItemTemplate = itemTemplate;
            FriendlyEscapedItems.ItemTemplate = itemTemplate;
            HostileStationItem.HeaderTemplate = itemTemplate;
            HostileCombatantItems.ItemTemplate = itemTemplate;
            HostileNonCombatantItems.ItemTemplate = itemTemplate;
            HostileDestroyedItems.ItemTemplate = itemTemplate;
            HostileAssimilatedItems.ItemTemplate = itemTemplate;
            HostileEscapedItems.ItemTemplate = itemTemplate;

            DataTemplate civFriendTemplate = TryFindResource("FriendTreeTemplate") as DataTemplate;

            // friend civilizations summary
            FriendCivilizationsItems.ItemTemplate = civFriendTemplate;

            FriendCivilizationsItems.DataContext = _friendlyCivs;



            FriendlyCivs = _friendlyCivs; // just a dummy to avoid: Error: 40 : BindingExpression path error:

            DataTemplate civTemplate = TryFindResource("OthersTreeSummaryTemplate") as DataTemplate;
            // other civilizations summary for targeting
            OtherCivilizationsSummaryItem1.ItemTemplate = civTemplate;

            OtherCivilizationsSummaryItem1.DataContext = _otherCivs; // ListBox data context set to OtherCivs

            //OtherCivs = _otherCivs; // just a dummy to avoid: Error: 40 : BindingExpression path error:

            _targeted_civ_1 = null;
            _targeted_civ_2 = null;

            _onlyFireIfFiredApp_1 = new Civilization
            {
                //_onlyFireIfFiredApp_1.ShortName = "Only Return Fire";
                ShortName = ResourceManager.GetString("ONLY_RETURN_FIRE")
                ,
                CivID = 888
                ,
                Key = "Only Return Fire"
                //, Image = @"Resources/Images/__unknown.png"
                //TargetCiv1Status = "",
                //TargetCiv2Status = ""

            };
            //_onlyFireIfFiredApp_1.Image = @"Resources/Images/__unknown.png";

            //_targeted_civ_1 = (Civilization)radioButton1.DataContext;
            //_targeted_civ_1 = this.

            try
            {
                if (_otherCivs != null)
                {
                    _targeted_civ_1 = GameContext.Current.CivilizationManagers[_otherCivs.FirstOrDefault().CivID].Civilization;
                }

                //Debugger.Break();
            }
            catch
            {
                Debugger.Break();
            }



            // be careful for activated ... does the game proceed into the next turn ??
            _onlyFireIfFiredApp_2 = new Civilization
            {
                //_onlyFireIfFiredApp_1.ShortName = "Only Return Fire";
                ShortName = ResourceManager.GetString("ONLY_RETURN_FIRE")
    ,
                CivID = 888
    ,
                Key = "Only Return Fire"
                //TargetCiv1Status = "",
                //TargetCiv2Status = ""

            };
            // The click of "Only Return Fire" radio button by human player
            // _targeted_civ_1 = new Civilization();
            _targeted_civ_1 = _onlyFireIfFiredApp_1;

            if (OtherCivs != null)
            {

                _targeted_civ_1 = OtherCivs[0];  // 2026-08-02 test
            }

            // _targeted_civ_2 = new Civilization();
            _targeted_civ_2 = _onlyFireIfFiredApp_2;

        }

        private void OnCombatUpdateReceived(DataEventArgs<CombatUpdate> args)
        {
            HandleCombatUpdate(args.Value);
        }


        private void HandleCombatUpdate(CombatUpdate _update)
        {
            this._update = _update;
            //_text_combatWindow = _newline; // dummy - just keep
            string _text = "";

            string _text_combatWindow = "Step_6787:; "
                + GameEngine.LocationString(this._update.Location.ToString())
                + " > CombatID= " /*+ _update.CombatID + ": " + "Red Alert at "*/

                + " > Friendly site= " + this._update.Assets_Friendly.Count()
                + " - "
                + this._update.Assets_Hostile.Count() + " Hostile site "
                ;
            //Console.WriteLine(_text_combatWindow);
            //GameLog.Client.EventsDetails.DebugFormat(_text_combatWindow);



            //List<CivilizationManager> _civs = new List<CivilizationManager>();
            CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[_appContext.LocalPlayer.CivID];


            foreach (CombatAssets assets in _update.Assets_Friendly)
            {
                if (assets.Owner == _appContext.LocalPlayer.Empire)
                {
                    _Assets_player = assets;
                    _Assets_player.CombatID = this._update.CombatID;
                    // CombatAssets.CombatID has an internal setter; avoid setting it from the client assembly.
                    // The combat ID should already be set by the source of the _update. Do not attempt to assign here.
                    //break;
                }
                //else
                //{
                //    _Assets_others = assets;
                //    //CombatHelper.CivName_GetOthers(assets);
                //}
            }

            //if (_Assets_player == null)
            //{
            //    _Assets_player = _update.Assets_Friendly[0];
            //}


            //if (_Assets_others == null) // && _update != null && _update.Assets_Hostile.Count() >0)
            //{
            //    _Assets_others = _update.Assets_Hostile[0];
            //}

            //FriendlyCivs.Add(_update.Assets_Friendly[0].Owner); // test 

            //OtherCivs.Add(_update.Assets_Hostile[0].Owner); // test 

            //CombatHelper.CivName_GetOthers(_update.Assets_Hostile);
            //CombatHelper.CivFirePowerText_GetOthers(_update.Assets_Hostile);

            //if (_update.Assets_Hostile.Count > 0)
            //{
            //    CombatHelper.CivName_GetOthers(_update.Assets_Hostile);
            //}

            //foreach (var item in _update.)
            //{

            //}


            ;

            int _i_max = _update.Assets_Hostile.Count;

            for (int i = 0; i < _i_max; i++)
            {
                switch (i)
                {
                    case 0:
                        _update._civ_right_1_Name = _update.Assets_Hostile[i].Owner.ToString();
                        _update._civ_right_1_Insignia = _update._civ_right_1_Name;
                        _update._civ_right_1_Insignia = _update._civ_right_1_Insignia.Replace(" ", "");
                        if (_update.Owner != _update.Assets_Hostile[i].Owner)
                        {
                            _update._civ_right_1_Status = GameContext.Current.DiplomacyData[_update.Owner, _update.Assets_Hostile[i].Owner].Status.ToString();
                        }
                        else
                        {
                            _update._civ_right_1_Status = "Error";
                        }

                        break;
                    case 1:
                        _update._civ_right_2_Name = _update.Assets_Hostile[i].Owner.ToString();
                        _update._civ_right_2_Insignia = _update._civ_right_2_Name;
                        _update._civ_right_2_Insignia = _update._civ_right_2_Insignia.Replace(" ", "");
                        _update._civ_right_2_Status = _update.Civ_right_2_Status;
                        //if (_update.Owner != _update.Assets_Hostile[i].Owner)
                        //{
                        //    //_update._civ_right_2_Status = GameContext.Current.DiplomacyData[_update.Owner, _update.Assets_Hostile[i].Owner].Status.ToString();
                        //}
                        //else
                        //{
                        //    _update._civ_right_2_Status = "Error";
                        //}
                        break;
                    case 2:
                        _update._civ_right_3_Name = _update.Assets_Hostile[i].Owner.ToString();
                        _update._civ_right_3_Insignia = _update._civ_right_3_Name;
                        _update._civ_right_3_Insignia = _update._civ_right_3_Insignia.Replace(" ", "");
                        _update._civ_right_3_Status = _update.Civ_right_3_Status;
                        break;
                    case 3:
                        _update._civ_right_4_Name = _update.Assets_Hostile[i].Owner.ToString();
                        _update._civ_right_4_Insignia = _update._civ_right_4_Name;
                        _update._civ_right_4_Insignia = _update._civ_right_4_Insignia.Replace(" ", "");
                        _update._civ_right_4_Status = _update.Civ_right_4_Status;
                        break;

                    default:
                        break;
                }
            }

            //if (_update.Civ_right_2_Insignia == "BlackInsignia") _update.Civ_right_2_FirePower_Text = "";
            //if (_update.Civ_right_3_Insignia == "BlackInsignia") _update.Civ_right_3_FirePower_Text = "";
            //if (_update.Civ_right_4_Insignia == "BlackInsignia") _update.Civ_right_4_FirePower_Text = "";



            //if (_update.Assets_Hostile[i] == null)
            //{
            //    //List<CombatAssets> _assets;
            //    //foreach (var item in _update.Assets_Hostile[i])
            //    //{
            //    //    _assets.Add(item);
            //    //}
            //    //= _update.Assets_Hostile[i].;
            //    //CombatHelper.CivName_GetOthers(assets);
            //    //_update._civ_right_1_FirePower_Text  = CombatHelper.CivFirePowerText_GetOthers(_update.Assets_Hostile[i]);

            //    _update._civ_right_1_Name = _update.Assets_Hostile[i].Owner.ToString();
            //    _update._civ_right_1_Insignia = _update._civ_right_1_Name;
            //    _update._civ_right_1_Insignia = _update._civ_right_1_Insignia.Replace(" ", "");
            //    //_civ_right_1_Name = _civNameList[i];
            //    //Civ_right_1_FirePowers  0   int


            //}
            ////}

            DataContext = this._update;

            SubHeader2Text.Text = string.Format(ResourceManager.GetString("COMBAT_TEXT_DURABILITY"));

            //, _update.Sector.Name);

            // as long as (relevant) hostileassets is not null
            if (_update.CombatUpdate_IsCombatOver)  // Combat is over
            {
                _text = "Step_3381:; Combat is over ";
                //if (Write_Combat_Directly) Console.WriteLine(_text);x
                DialogResult = true;
                Close();
                // -----------------------------------------------------
                //if (_update.CombatUpdate_IsCombatOver)
                //{
                string _newline = Environment.NewLine;
                //string _newline = Environment.NewLine;

                Civilization _localPlayer = _appContext.LocalPlayer.Empire;
                MapLocation _loc = _update.Location;




                string _civ2 = "";
                if (_update.Civ_right_2_Name != "")
                {
                    _civ2 = _update.Civ_right_2_Name;
                }

                string _civ3 = "";
                if (_update.Civ_right_3_Name != "")
                {
                    _civ3 = _update.Civ_right_3_Name;
                }

                string _civ4 = "";
                if (_update.Civ_right_4_Name != "")
                {
                    _civ4 = _update.Civ_right_4_Name;
                }

                //string _allFriendlyAssetsText = "";


                //string _allHostileAssetsText = "";


                string _resultHeaderText = this._update.Owner.ToString().ToUpper() + ":  --- RESULT for  > Combat" // at = " + _update.CombatID
                                                                                                                   //+ " Round= " + _update.RoundNumber
                    + " at " + _update.Location.ToString()
                    + " ---"

                    /*+ _newline*/
                    //+ " > Durability " + _update.FriendlyEmpireStrength + " vs " + _update.AllHostileEmpireStrength
                    ; // + _newline

                //string _resultText =
                ////_update.Owner.ToString().ToUpper() + " > Combat" // at = " + _update.CombatID
                ////                              //+ " Round= " + _update.RoundNumber
                ////    + " at " + _update.Location.ToString() /*+ _newline*/
                ////    + " > Durability " + _update.FriendlyEmpireStrength + " vs " + _update.AllHostileEmpireStrength + _newline
                //    "----------------------------------------------------------------------------------------------------------------"
                ////    //+ _update.Civ_right_1_FirePowers + " = " + _update.Civ_right_1_FirePower_Text + _newline
                ////    //+ _newline + _update.Owner + _newline
                ////    //+ _update.Civ_right_1_Name + _newline
                //    + _allFriendlyAssetsText + _newline
                //    + _newline
                //    + _allHostileAssetsText + _newline
                //    ;

                // No Output, no MessageBox here !!

                //    MessageDialogResult _result = MessageDialog.Show(_resultHeaderText
                //        , _resultText, MessageDialogButtons.Ok);

                //Again:;
                //    if (_result != MessageDialogResult.Ok)
                //    {
                //        Thread.Sleep(100);
                //        goto Again;
                //    }



                string _combatText = "Red Alert at " + this._update.Sector.Location + " > ";
                if (this._update.IsStandoff)
                {
                    _combatText += string.Format(ResourceManager.GetString("COMBAT_STANDOFF"));
                    HeaderText.Text = ResourceManager.GetString("COMBAT_HEADER") + " >>  "
                        + _text_combatWindow;
                    SubHeaderText.Text = string.Format(
                        ResourceManager.GetString("COMBAT_TEXT_STANDOFF"),
                        this._update.Sector.Name);
                    _text_combatWindow += _combatText + " - no winner";

                    //CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[_appContext.LocalPlayer.CivID];
                    _player_civM.SitRepEntries.Add(new ReportEntry_CoS(_player_civM.Civilization, this._update.Sector.Location, _text_combatWindow, "", "", SitRepPriority.Red));

                    //_player_civM.SitRepEntries.Add(new CombatSummarySitRepEntry(_player_civM.Civilization, _update.Sector.Location,
                    //    string.Format(ResourceManager.GetString("COMBAT_TEXT_STANDOFF"), _update.Sector.Name)));
                    Console.WriteLine("Step_6884:; " + _text_combatWindow);


                }
                else if (_Assets_player.HasSurvivingAssets || _Assets_player.Ships_Escaped.Count > 0)
                {
                    _combatText += string.Format(ResourceManager.GetString("COMBAT_VICTORY"));

                    HeaderText.Text = ResourceManager.GetString("COMBAT_HEADER") + " >>  "
                        + string.Format(ResourceManager.GetString("COMBAT_VICTORY"));

                    SubHeaderText.Text = string.Format(
                        ResourceManager.GetString("COMBAT_TEXT_VICTORY"),
                        this._update.Sector.Name);

                    _text_combatWindow = _combatText + " - we were victorious !";

                    //CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[_appContext.LocalPlayer.CivID];
                    _player_civM.SitRepEntries.Add(new ReportEntry_CoS(_player_civM.Civilization, this._update.Sector.Location, _text_combatWindow, "", "", SitRepPriority.Red));
                    Console.WriteLine("Step_6886:; " + _text_combatWindow);
                }
                else
                {
                    _combatText += string.Format(ResourceManager.GetString("COMBAT_DEFEAT"));

                    HeaderText.Text = ResourceManager.GetString("COMBAT_HEADER") + " >>  "
                        + string.Format(ResourceManager.GetString("COMBAT_DEFEAT"));

                    SubHeaderText.Text = string.Format(
                        ResourceManager.GetString("COMBAT_TEXT_DEFEAT"),
                        this._update.Sector.Name);

                    _text_combatWindow = _combatText + " - we were not victorious !";




                    //CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[_appContext.LocalPlayer.CivID];
                    _player_civM.SitRepEntries.Add(new ReportEntry_CoS(_player_civM.Civilization, this._update.Sector.Location, _text_combatWindow, "", "", SitRepPriority.Red));
                    Console.WriteLine("Step_6888:; " + _text_combatWindow);
                }

            }
            else // combat is not over
            {
                HeaderText.Text = ResourceManager.GetString("COMBAT_HEADER"); // + ": "
                                                                              //+ String.Format(ResourceManager.GetString("COMBAT_ROUND"), _update.RoundNumber);
                SubHeaderText.Text = string.Format(
                    ResourceManager.GetString("COMBAT_TEXT_ENCOUNTER"),
                    this._update.Sector.Name);

                //_soundPlayer.PlayFile("Resources/SoundFX/REDALERT.ogg");
                //SoundPlayer soundPlayer = new SoundPlayer("Resources/SoundFX/REDALERT.wav");
                {
                    if (File.Exists("Resources/SoundFX/REDALERT.ogg") && ClientSettings.Current.EnableSoundRedAlert)
                    //if (File.Exists("Resources/SoundFX/REDALERT.wav") && ClientSettings.Current.EnableSoundRedAlert)
                    {
                        //ToDo
                        //_soundPlayer.PlayFile("Resources/SoundFX/REDALERT.ogg");
                        //soundPlayer.Play();
                    }
                }
            }
            //SubHeader2Text.Text = string.Format(
            //    ResourceManager.GetString("COMBAT_TEXT_DURABILITY"),
            //    _update.Sector.Name);

            //int _otherFirePower = 0;



            //if (Civ_right_2_FirePowers != 0) _otherFirePower += Civ_right_2_FirePowers;
            //if (_update.Civ_right_3_FirePowers != 0) _otherFirePower += _update.Civ_right_3_FirePowers;
            //if (_update.Civ_right_4_FirePowers != 0) _otherFirePower += _update.Civ_right_4_FirePowers;

            //_update.GetCivFirePowers
            _text_combatWindow = GameEngine.LocationString(_update.Location.ToString()) + " Red Alert > "
                //+ " > our Fire_power_calculated: " + _update.Civ_right_1_FirePowers
                //+ " vs " + _update.Civ_right_2_FirePowers
                //+ " + " + _update.Civ_right_3_FirePowers
                //+ " + " + _update.Civ_right_4_FirePowers

                //+ _text_combatWindow 
                //+ _newline
                ;

            //CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[_appContext.LocalPlayer.CivID];
            _player_civM.SitRepEntries.Add(new ReportEntry_CoS(_player_civM.Civilization, this._update.Sector.Location, _text_combatWindow, "", "", SitRepPriority.Red));

            //_text_combatWindow = "Step_3456:; CombatID= " + _update.CombatID + ": " + _text_combatWindow;
            //Console.WriteLine(_text_combatWindow);
            //_combat_full_Report += _text_combatWindow + _newline;

            PopulateUnitTrees();

            //We need combat assets to be able to engage
            EngageButton.IsEnabled = this._update.Assets_Friendly.Any(fa => (fa.Ships_Combat.Count > 0) || (fa.Station != null));
            //We need combat assets to be able to rush the opposition
            RushButton.IsEnabled = this._update.Assets_Friendly.Any(fa => fa.Ships_Combat.Count > 0);
            //There needs to be transports in the opposition to be able to target them
            TransportsButton.IsEnabled = this._update.Assets_Hostile.Any(h => h.IsTransport);
            //We need at least 3 ships to create a formation
            FormationButton.IsEnabled = this._update.Assets_Friendly.Any(fa => fa.Ships_Combat.Count >= 3);
            //We need assets to be able to retreat
            RetreatButton.IsEnabled = this._update.Assets_Friendly.Any(fa => fa.Ships_Combat.Count > 0 || fa.Ships_NonCombat.Count > 0); // && fa.Owner != fa.Sector.Station.Owner);
            //Can hail

            HailButton.IsEnabled = this._update.Assets_Friendly.Any(fa => fa.Ships_Combat.Count > 0 || fa.Ships_NonCombat.Count > 0 || fa.Station != null); //(_update.RoundNumber == 1);

            UpperButtonsPanel.Visibility = _update.CombatUpdate_IsCombatOver ? Visibility.Collapsed : Visibility.Visible;
            LowerButtonsPanel.Visibility = _update.CombatUpdate_IsCombatOver ? Visibility.Collapsed : Visibility.Visible;
            CloseButton.Visibility = _update.CombatUpdate_IsCombatOver ? Visibility.Visible : Visibility.Collapsed;
            UpperButtonsPanel.IsEnabled = true;
            LowerButtonsPanel.IsEnabled = true;



            if (!IsVisible && _update.RoundNumber == 1)
            {
                _ = Dispatcher.BeginInvoke(DispatcherPriority.Normal, new NullableBoolFunction(ShowDialog));
            }


        }

        //private string CreateShipText(CombatUnit _ship, out string _shipText)
        //{
        //    _shipText = Environment.NewLine +
        //            "ICH: " + _ship.HullIntegrity
        //            + ", S: " + _ship.ShieldIntegrity
        //            //+ " f." + _ship.Owner.ShortName
        //            + " Ship " + GameEngine.Do_x_Digit_String(5, _ship.Source.ObjectID.ToString())
        //            + " - " + _ship.Source.OrbitalDesign.Key
        //            + " - " + _ship.Source.Name;
        //    return _shipText;
        //}

        private void ClearUnitTrees()
        {

            FriendlyStationItem.Header = null;
            FriendlyCombatantItems.Items.Clear();
            FriendlyNonCombatantItems.Items.Clear();
            FriendlyDestroyedItems.Items.Clear();
            FriendlyAssimilatedItems.Items.Clear();
            FriendlyEscapedItems.Items.Clear();
            HostileStationItem.Header = null;
            HostileCombatantItems.Items.Clear();
            HostileNonCombatantItems.Items.Clear();
            HostileDestroyedItems.Items.Clear();
            HostileAssimilatedItems.Items.Clear();
            HostileEscapedItems.Items.Clear();
            OtherCivilizationsSummaryItem1.Items.Clear();
            FriendCivilizationsItems.Items.Clear();

            //GameLog.Core.CombatDetails.DebugFormat("cleared all ClearUnitTrees");

        }

        private void PopulateUnitTrees()
        {
            ClearUnitTrees();
            foreach (CombatAssets friendlyAssets in _update.Assets_Friendly)
            {

                List<Civilization> shootingPlayerCivs = new List<Civilization>();
                string _text = "";

                if (friendlyAssets.Station != null)
                {
                    FriendlyStationItem.Header = friendlyAssets.Station;
                    shootingPlayerCivs.Add(friendlyAssets.Station.Owner);

                }
                if (friendlyAssets.Ships_Combat != null)
                {
                    foreach (CombatUnit shipStats in friendlyAssets.Ships_Combat)
                    {
                        _ = FriendlyCombatantItems.Items.Add(shipStats);
                        shootingPlayerCivs.Add(shipStats.Owner);

                    }
                }
                if (friendlyAssets.Ships_NonCombat != null)
                {
                    foreach (CombatUnit shipStats in friendlyAssets.Ships_NonCombat)
                    {
                        _ = FriendlyNonCombatantItems.Items.Add(shipStats);
                        shootingPlayerCivs.Add(shipStats.Owner);

                    }
                }
                foreach (CombatUnit shipStats in friendlyAssets.Ships_Destroyed)
                {
                    _ = FriendlyDestroyedItems.Items.Add(shipStats);

                }

                foreach (CombatUnit shipStats in friendlyAssets.Ships_Assimilated)
                {
                    _ = FriendlyAssimilatedItems.Items.Add(shipStats);
                }

                foreach (CombatUnit shipStats in friendlyAssets.Ships_Escaped)
                {
                    _ = FriendlyEscapedItems.Items.Add(shipStats);

                }

                shootingPlayerCivs = shootingPlayerCivs.Distinct().ToList();
                _friendlyCivs = shootingPlayerCivs;
                ;
                foreach (Civilization _friend in _friendlyCivs)
                {
                    _ = FriendCivilizationsItems.Items.Add(_friend); // a template for rach other civ
                    _text = "Step_5336:; cWindxaml.cs > _friendlyCivs containing = " + _friend.Key;
                    Console.WriteLine(_text);
                    //GameLog.Core.Combat.DebugFormat("_friendlyCivs containing = {0}", _friend.ShortName);
                }

            }

            /* Hostile (others) Assets */
            foreach (CombatAssets hostileAssets in _update.Assets_Hostile)
            {

                List<Civilization> otherCivs = new List<Civilization>();

                if (hostileAssets.Station != null)
                {
                    HostileStationItem.Header = hostileAssets.Station;
                    otherCivs.Add(hostileAssets.Station.Owner);

                }
                foreach (CombatUnit shipStats in hostileAssets.Ships_Combat)
                {
                    _ = HostileCombatantItems.Items.Add(shipStats);
                    otherCivs.Add(shipStats.Owner);
                }
                foreach (CombatUnit shipStats in hostileAssets.Ships_NonCombat)
                {
                    _ = HostileNonCombatantItems.Items.Add(shipStats);
                    otherCivs.Add(shipStats.Owner);
                }
                foreach (CombatUnit shipStats in hostileAssets.Ships_Escaped)
                {
                    _ = HostileEscapedItems.Items.Add(shipStats);

                }
                foreach (CombatUnit shipStats in hostileAssets.Ships_Destroyed)
                {
                    _ = HostileDestroyedItems.Items.Add(shipStats);

                }
                foreach (CombatUnit shipStats in hostileAssets.Ships_Assimilated)
                {
                    _ = HostileAssimilatedItems.Items.Add(shipStats);
                }
                _otherCivs = otherCivs.Distinct().ToList(); // adding Civilizations of the others into the field (a list) _otherCivs

                foreach (Civilization Other in _otherCivs)
                {
                    _ = OtherCivilizationsSummaryItem1.Items.Add(Other); // a template for rach other civ
                    GameLog.Core.Combat.DebugFormat("_otherCivs containing = {0}", Other.ShortName);

                }

            }
            _ = OtherCivilizationsSummaryItem1.Items.Add(_onlyFireIfFiredApp_1);
            ShowHideUnitTrees();
        }

        private void ShowHideUnitTrees()
        {
            FriendlyStationItem.Visibility = FriendlyStationItem.HasHeader ? Visibility.Visible : Visibility.Collapsed;
            FriendlyCombatantItems.Header = FriendlyCombatantItems.HasItems ? ResourceManager.GetString("COMBAT_COMBATANT_UNITS") : null;
            FriendlyCombatantItems.Visibility = FriendlyCombatantItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
            FriendlyNonCombatantItems.Header = FriendlyNonCombatantItems.HasItems ? ResourceManager.GetString("COMBAT_NON-COMBATANT_UNITS") : null;
            FriendlyNonCombatantItems.Visibility = FriendlyNonCombatantItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
            FriendlyDestroyedItems.Header = FriendlyDestroyedItems.HasItems ? ResourceManager.GetString("COMBAT_DESTROYED_UNITS") : null;
            FriendlyDestroyedItems.Visibility = FriendlyDestroyedItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
            FriendlyAssimilatedItems.Header = FriendlyAssimilatedItems.HasItems ? ResourceManager.GetString("COMBAT_ASSIMILATED_UNITS") : null;
            FriendlyAssimilatedItems.Visibility = FriendlyAssimilatedItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
            FriendlyEscapedItems.Header = FriendlyEscapedItems.HasItems ? ResourceManager.GetString("COMBAT_ESCAPED_UNITS") : null;
            FriendlyEscapedItems.Visibility = FriendlyEscapedItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
            HostileStationItem.Visibility = HostileStationItem.HasHeader ? Visibility.Visible : Visibility.Collapsed;
            HostileCombatantItems.Header = HostileCombatantItems.HasItems ? ResourceManager.GetString("COMBAT_COMBATANT_UNITS") : null;
            HostileCombatantItems.Visibility = HostileCombatantItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
            HostileNonCombatantItems.Header = HostileNonCombatantItems.HasItems ? ResourceManager.GetString("COMBAT_NON-COMBATANT_UNITS") : null;
            HostileNonCombatantItems.Visibility = HostileNonCombatantItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
            HostileDestroyedItems.Header = HostileDestroyedItems.HasItems ? ResourceManager.GetString("COMBAT_DESTROYED_UNITS") : null;
            HostileDestroyedItems.Visibility = HostileDestroyedItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
            HostileAssimilatedItems.Header = HostileAssimilatedItems.HasItems ? ResourceManager.GetString("COMBAT_ASSIMILATED_UNITS") : null;
            HostileAssimilatedItems.Visibility = HostileAssimilatedItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
            HostileEscapedItems.Header = HostileEscapedItems.HasItems ? ResourceManager.GetString("COMBAT_ESCAPED_UNITS") : null;
            HostileEscapedItems.Visibility = HostileEscapedItems.HasItems ? Visibility.Visible : Visibility.Collapsed;

            OtherCivilizationsSummaryItem1.Visibility = OtherCivilizationsSummaryItem1.HasItems ? Visibility.Visible : Visibility.Collapsed;
            FriendCivilizationsItems.Visibility = FriendCivilizationsItems.HasItems ? Visibility.Visible : Visibility.Collapsed;
        }
        private void TargetButton1_Click(object sender, RoutedEventArgs e)
        {
            RadioButton radioButton1 = (RadioButton)sender;
            _targeted_civ_1 = (Civilization)radioButton1.DataContext;

            //GameLog.Core.CombatDetails.DebugFormat("Secondary Target is set to theTargetCiv = {0}", _targeted_civ_2.ShortName);
            string _text_combatWindow = "Step_5486:; TargetButton1_Click is set to .. > " + _targeted_civ_1.ShortName;
            Console.WriteLine(_text_combatWindow);
            //GameLog.Core.CombatDetails.DebugFormat(_text_combatWindow); //theTargeted1Civ);

            if (_targeted_civ_1.ShortName == "Only Return Fire" && _targeted_civ_2.ShortName == "Only Return Fire")
            {
                EngageButton.IsEnabled = false;
                RushButton.IsEnabled = false;
                TransportsButton.IsEnabled = false;

                //radioButton1.i = true;  // pres-set the first button to FIRE
            }
            else
            {
                EngageButton.IsEnabled = true;
                RushButton.IsEnabled = true;
                TransportsButton.IsEnabled = true;
            }
            TransportsButton.IsEnabled = _update.Assets_Hostile.Any(ha => ha.Ships_Combat.Any(ncs => (ncs.Source.OrbitalDesign.ShipType == "Transport") && ((ncs.Owner == _targeted_civ_1) || (ncs.Owner == _targeted_civ_2))))
                || _update.Assets_Hostile.Any(ha => ha.Ships_NonCombat.Any(ncs => (ncs.Source.OrbitalDesign.ShipType == "Transport") && ((ncs.Owner == _targeted_civ_1) || (ncs.Owner == _targeted_civ_2))));

        }

        private void TargetButton2_Click(object sender, RoutedEventArgs e)
        {
            RadioButton radioButton2 = (RadioButton)sender;
            _targeted_civ_2 = (Civilization)radioButton2.DataContext;

            string _text_combatWindow = "Step_5487:; Secondary Target is set to .. > " + _targeted_civ_2.ShortName;
            Console.WriteLine(_text_combatWindow);
            //GameLog.Core.CombatDetails.DebugFormat(_text_combatWindow);

            if (_targeted_civ_1.ShortName == "Only Return Fire" && _targeted_civ_2.ShortName == "Only Return Fire")
            {
                EngageButton.IsEnabled = false;
                RushButton.IsEnabled = false;
                TransportsButton.IsEnabled = false;
            }
            else
            {
                EngageButton.IsEnabled = true;
                RushButton.IsEnabled = true;
                TransportsButton.IsEnabled = true;
            }
            TransportsButton.IsEnabled = _update.Assets_Hostile.Any(ha => ha.Ships_Combat.Any(ncs => (ncs.Source.OrbitalDesign.ShipType == "Transport") && ((ncs.Owner == _targeted_civ_1) || (ncs.Owner == _targeted_civ_2))))
               || _update.Assets_Hostile.Any(ha => ha.Ships_NonCombat.Any(ncs => (ncs.Source.OrbitalDesign.ShipType == "Transport") && ((ncs.Owner == _targeted_civ_1) || (ncs.Owner == _targeted_civ_2))));
        }

        private void OnOrderButtonClicked(object sender, RoutedEventArgs e)
        {
            CombatOrder order = CombatOrder.Retreat;
            if (sender == EngageButton)
            {
                order = CombatOrder.Engage;
            }

            if (sender == TransportsButton)
            {
                order = CombatOrder.Transports;
            }

            if (sender == FormationButton)
            {
                order = CombatOrder.Formation;
            }

            if (sender == RushButton)
            {
                order = CombatOrder.Rush;
            }

            if (sender == HailButton)
            {
                order = CombatOrder.Hail;
            }

            if (sender == EscapeButton)
            {
                order = CombatOrder.Retreat;
            }

            CivilizationManager _player_civM = GameContext.Current.CivilizationManagers[_appContext.LocalPlayer.CivID];

            string _text_combatWindow = /*"###########################" +*/
                GameEngine.LocationString(_update.Location.ToString())
                + " > Red Alert at " + _update.Sector
                + " > Target 1: " + _targeted_civ_1.Name + ", 2: " + _targeted_civ_2.Name
                + " > Player's choice: " + order /*+ " button was clicked by player "*/
                ;

            _player_civM.SitRepEntries.Add(new ReportEntry_NoAction(_player_civM.Civilization
                , _text_combatWindow, "", "", SitRepPriority.Yellow));


            UpperButtonsPanel.IsEnabled = false;
            LowerButtonsPanel.IsEnabled = false;
            // send targets before order - order updates
            ClientCommands.SendCombatTarget1.Execute(CombatHelper.GenerateBlanketTargetPrimary(_Assets_player, _targeted_civ_1));
            ClientCommands.SendCombatTarget2.Execute(CombatHelper.GenerateBlanketTargetSecondary(_Assets_player, _targeted_civ_2));
            ClientCommands.SendCombatOrders.Execute(CombatHelper.GenerateBlanketOrders(_Assets_player, order));

            _text_combatWindow = "Step_5389:; " + _text_combatWindow + " <<< ";
            Console.WriteLine(_text_combatWindow);
            //GameLog.Client.Combat.DebugFormat(_text_combatWindow_combatWindow);
            //Debugger.Break();

            DialogResult = true;
            Close();
        }

        private void OnCloseButtonClicked(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
            //_combatWindowVisible = false;
        }

        //private void OnEscapeButtonClicked(object sender, RoutedEventArgs e)
        //{
        //    DialogResult = true;
        //    this.Close();
        //}

    }
}

