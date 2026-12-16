using BountySystem;
using Cards.EnemyCards.FrogCards;
using Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LevelSelectInformation.StageInformation;

namespace SceneBuilder
{
    public record RevivablePlayers() : IQuery<List<PlayerClass>>;
    public class PrincessFrogCombatSceneBuilder : SceneBuilder
    {
        [SerializeField] private Vector3 playersPosition;
        [SerializeField] private Vector3 enemiesPosition;

        [SerializeField] private Jackie jackiePrefab;
        [SerializeField] private Ives ivesPrefab;

        [SerializeField] private PrincessFrog princessFrogPrefab;
        [SerializeField] private QueenBeetle queenBeetlePrefab;
        [SerializeField] private Beetle[] beetlePrefabs;
        [SerializeField] private WasteFrog frogPrefab;
        [SerializeField] private SlimeStack slimePrefab;

        [SerializeField] private GameObject entityContainer;
        public bool instakill;

#nullable enable
        private IBounties? bounty = null;
        private readonly List<EnemyClass> currentMinions = new();
        private readonly List<PlayerClass> revivablePlayers = new();

        protected override void Build()
        {
            bounty = BountyManager.Instance.ActiveBounty;
            
            SpawnAll(DeterminePlayers(), EntityTeam.PlayerTeam, playersPosition);
            SpawnAll(DetermineEnemies(), EntityTeam.EnemyTeam, enemiesPosition);
            this.Answer<RevivablePlayers, List<PlayerClass>>(_ => revivablePlayers);
        }

        public void OnEnable()
        {
            EntityClass.OnEntitySpawn += HandleEntityChange;
            EntityClass.OnEntityDeath += HandleEntityChange;
        }

        public void OnDisable()
        {
            EntityClass.OnEntitySpawn -= HandleEntityChange;
            EntityClass.OnEntityDeath -= HandleEntityChange;
        }
        private List<GameObject> DetermineBurpSpawnable()
        {
            List<GameObject> list = new();

            if (bounty?.ContractSet.Contains(EnemySpawningContracts.FROG_SPAWN) == true)
            {
                list.Add(frogPrefab.gameObject);
            } 
            else if (bounty?.ContractSet.Contains(EnemySpawningContracts.SLIME_SPAWN) == true)
            {
                list.Add(slimePrefab.gameObject);
            }
            else
            {
                list.AddRange(beetlePrefabs.Select(beetle => beetle.gameObject));
            }

            return list;
        }

        private BlessBuffTarget DetermineBlessTarget() => bounty?.ContractSet switch {
                null => BlessBuffTarget.Resonate,
                var set when set.Contains(EnemySpawningContracts.FROG_SPAWN) => BlessBuffTarget.Flow,
                var set when set.Contains(EnemySpawningContracts.SLIME_SPAWN) => BlessBuffTarget.Accuracy,
                _ => BlessBuffTarget.Resonate
        };

        private GameObject[] DeterminePlayers()
        {
            List<GameObject> list = new();

            if (bounty?.ContractSet.Contains(PlayerContracts.SOLO_JACKIE) == true)
            {
                list.Add(jackiePrefab.gameObject);
            } 
            else
            {
                list.Add(jackiePrefab.gameObject);
                list.Add(ivesPrefab.gameObject);
            }

            return list.ToArray();
        }

        private GameObject[] DetermineEnemies()
        {
            List<GameObject> list = new();

            if (bounty?.ContractSet.Contains(EnemySpawningContracts.FROG_SPAWN) == true)
            {
                list.Add(frogPrefab.gameObject);
                list.Add(frogPrefab.gameObject);
                list.Add(frogPrefab.gameObject);
            }
            else if (bounty?.ContractSet.Contains(EnemySpawningContracts.SLIME_SPAWN) == true)
            {
                list.Add(slimePrefab.gameObject);
                list.Add(slimePrefab.gameObject);
            }
            else if (bounty?.ContractSet.Contains(EnemySpawningContracts.QUEEN_BEETLE_SPAWN) == true)
            {
                list.Add(queenBeetlePrefab.gameObject);
            }
            else
            {
                list.AddRange(beetlePrefabs.Select(beetle => beetle.gameObject));
            }

            list.Add(princessFrogPrefab.gameObject);

            return list.ToArray();
        }

        //These adjustments are made one frame before Start runs on princess frog.
        private void AdjustPrincessFrog(PrincessFrog princessFrog)
        {
            princessFrog.EncounterBlessTarget = DetermineBlessTarget();
            if (bounty == null) return;

            if (bounty.ContractSet.Contains(PrincessFrogContracts.ADDITIONAL_ATTACK))
            {
                princessFrog.NumberOfAttacks = 3;
            }

            if (bounty.ContractSet.Contains(PrincessFrogContracts.EXTRA_HEALTH))
                princessFrog.StartingHealth = 75;

            if (bounty.ContractSet.Contains(PrincessFrogContracts.EXTRA_RESONANCE))
            {
                princessFrog.AddStacks(Resonate.buffName, 1);
            }
        }

        private void AdjustPlayerClass(PlayerClass playerClass)
        {
            if (bounty?.ContractSet.Contains(PlayerContracts.DECREASED_HAND_SIZE) == true)
            {
                playerClass.handSize = 3;
            } else if (instakill)
            {
                playerClass.AddStacks(Accuracy.buffName, 900);
                playerClass.AddStacks(Resonate.buffName, 900);
            }
        }

        private void AdjustEnemyClass(EnemyClass enemyClass)
        {
            enemyClass.TargetingWeights = delegate (EntityClass entity)
            {
                return entity.Team switch
                {
                    EntityTeam.PlayerTeam => 100,
                    EntityTeam.NeutralTeam when bounty?.ContractSet.Contains(PlayerContracts.SOLO_JACKIE) == true => 33,
                    EntityTeam.NeutralTeam => 20,
                    _ => 0
                };
            };
        }

        private void SpawnAll(GameObject[] prefabs, EntityTeam team, Vector3 position)
        {
            var positions = PositionsFrom(position, team, prefabs.Length);
            for (var i = 0; i < prefabs.Length; i++)
            {
                Spawn(prefabs[i], positions[i]);
            }
        }

        private void Spawn(GameObject prefab, Vector3 position)
        {
            var spawn = Instantiate(prefab, position, Quaternion.identity, entityContainer.transform);
            var entity = spawn.GetComponent<EntityClass>();

            if (entity is PrincessFrog princessFrog)
            {
                princessFrog.OwnedMinions = currentMinions;
                AdjustPrincessFrog(princessFrog);
            } 
            else if (entity is QueenBeetle queen)
            {
                queen.IntializeChildBeetles(new());
                SetupStaggerOverride(queen);
            }
            else if (entity is EnemyClass enemyClass)
            {
                AdjustEnemyClass(enemyClass);
                SetupStaggerOverride(enemyClass);
            }
            else if (entity is PlayerClass playerClass)
            {
                AdjustPlayerClass(playerClass);
                SetupRevivable(playerClass);
            }
        }

        private void SetupStaggerOverride(EnemyClass minion)
        {
            currentMinions.Add(minion);
            minion.DeathHandler = minion.PassOut;
        }

        private void SetupRevivable(PlayerClass player)
        {
            revivablePlayers.Add(player);
            player.DeathHandler = player.DieRevivable;
        }

        private void UpdateEnemyLayout()
        {
            List<EntityClass> spawns = new GetTeammates(EntityTeam.EnemyTeam).Query() ?? new();
            spawns = spawns.OrderByDescending(x => x is QueenBeetle).ToList();
            var containsQueen = spawns.Any(q => q is QueenBeetle);

            if (!containsQueen && ContractExists(EnemySpawningContracts.QUEEN_BEETLE_SPAWN))
            {
                var positionCount = spawns.Count + 1;
                var pos = PositionsFrom(enemiesPosition, EntityTeam.EnemyTeam, positionCount);
                for (var i = 1; i < positionCount; i++)
                {
                    Vector3 returnPos = entityContainer.transform.position + pos[i];
                    spawns[i - 1].SetReturnPosition(returnPos);
                }
            } else
            {
                var positions = PositionsFrom(enemiesPosition, EntityTeam.EnemyTeam, spawns.Count);
                for (var i = 0; i < spawns.Count; i++)
                {
                    Vector3 queenBuffer = new(0, -1.2f, 0);
                    Vector3 returnPosition = entityContainer.transform.position + positions[i];
                    var notLast = i != spawns.Count - 1;
                    var largeCount = spawns.Count > 4;
                    var notQueenEntity = spawns[i] is not QueenBeetle;

                    if (containsQueen && notQueenEntity && (!largeCount || notLast))
                        returnPosition += queenBuffer;

                    spawns[i].SetReturnPosition(returnPosition);
                }
            }
        }

        private void UpdatePlayerLayout()
        {
            List<EntityClass> players = new GetTeammates(EntityTeam.PlayerTeam).Query() ?? new();


            var positions = PositionsFrom(playersPosition, EntityTeam.PlayerTeam, players.Count);
            for (var i = 0; i < players.Count; i++)
            {
                players[i].SetReturnPosition(entityContainer.transform.position + positions[i]);
            }
        }

        private void HandleEntityChange(EntityClass entity)
        {
            UpdatePlayerLayout();
            if (ContractExists(EnemySpawningContracts.QUEEN_BEETLE_SPAWN)) UpdateEnemyLayout();
        }

        private Vector3[] PositionsFrom(Vector2 centerCoordinate, EntityTeam team, int count)
        {
            var dx = DetermineDx(team, count);
            var dy = DetermineDY(team, count);

            var height = (count - 1) * dy;
            var top = centerCoordinate.y + height / 2f;

            var positions = new Vector3[count];
            for (var i = 0; i < count; i++)
            {
                positions[i] = new Vector3(centerCoordinate.x + (i % 2 == 0 ? 1f : -1f) * dx, top - i * dy);
            }

            return positions;
        }

        float DetermineDx(EntityTeam team, int count) => team switch
        {
            EntityTeam.EnemyTeam when ContractExists(EnemySpawningContracts.QUEEN_BEETLE_SPAWN) => -1.5f,
            EntityTeam.EnemyTeam => -1.2f,
            EntityTeam.PlayerTeam => 1f,
            _ => 1f,
        };

        float DetermineDY(EntityTeam team, int count) => team switch {
            EntityTeam.EnemyTeam when ContractExists(EnemySpawningContracts.QUEEN_BEETLE_SPAWN) => 1.2f,
            EntityTeam.PlayerTeam => 1.1f,
            _ => 1f,
        };

        private bool ContractExists(IContracts contract)
        {
            return bounty?.ContractSet.Contains(contract) == true;
        }
    }
}