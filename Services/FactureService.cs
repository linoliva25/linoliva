using tech_software_engineer_consultant_int_backend.Models;
using tech_software_engineer_consultant_int_backend.Repositories;
using System;
using System.Collections.Generic;
using tech_software_engineer_consultant_int_backend.DTO.FacturesDTOs;
using NuGet.Protocol.Core.Types;
using tech_software_engineer_consultant_int_backend.DTO.BLDTO;

namespace tech_software_engineer_consultant_int_backend.Services
{
    public class FactureService : IFactureService
    {
        private readonly IFactureRepository factureRepository;
        private readonly ISequenceRepository<Sequence> sequenceRepository;
        private readonly IBLService bLService;

        public FactureService(IFactureRepository repository, ISequenceRepository<Sequence> _sequenceRepository, IBLService _bLService)
        {
            factureRepository = repository;
            sequenceRepository = _sequenceRepository;
            bLService = _bLService;
        }

        public async Task<bool> AddFacture(FactureCreateDTO factureCreateDTO)
        {
            // Convertir FactureCreateDTO en Facture
            Facture facture = factureCreateDTO.ToFactureEntity();

            // Récupérer les BonDeLivraison à partir des références
            var bonDeLivraisons = await bLService.GetBonDeLivraisonsByRefs(factureCreateDTO.ListeRefsBLs);
            facture.ListeBL = bonDeLivraisons;

            // Générer la référence de la facture
            string referenceFacture = await this.GenerateNextReference();
            facture.ReferenceFacture = referenceFacture;

            // Calculer les montants
            facture.MontantHTFacture = this.CalculerMontantTotalHT(facture);
            facture.MontantTTCFacture = this.CalculerMontantTotalTTC(facture);

            // Ajouter la facture à la base de données
            return await factureRepository.AddFacture(facture);
        }


        public async Task<string> GenerateNextReference()
        {
            var sequence = sequenceRepository.GetSequenceByName("Facture");
            

            if (sequence == null)
            {
                sequence = new Sequence { Name = "Facture", NextValue = 1 };
                await sequenceRepository.AddSequence(sequence);
            }
            else
            {
                sequence.NextValue++;
                await sequenceRepository.UpdateSequence(sequence);
            }

            return $"FRK-{sequence.NextValue:D5}";
        }




        public async Task<List<FactureDTO>> GetFactures()
        {
            List<Facture> listFactures = await factureRepository.GetAllFactures();

            if (listFactures == null)
                return new List<FactureDTO>();
            else
            {
                List<FactureDTO> factureDTOs = new List<FactureDTO>();
                foreach (Facture facture in listFactures)
                {
                    factureDTOs.Add(FactureDTO.FromFactureEntity(facture));
                }
                return factureDTOs;
            }            
        }

        public async Task<List<FactureDTO>> GetListeFacturesByOwner(string ownerId)
        {
            List<Facture> factures = await factureRepository.GetListeFacturesByOwner(ownerId);

            List<FactureDTO> factureDTOs = factures.Select(facture => FactureDTO.FromFactureEntity(facture)).ToList();
            return factureDTOs;
        }

        public async Task<FactureDTO?> GetFactureById(int id)
        {
            Facture? existingFacture = await factureRepository.GetFactureById(id);
            if (existingFacture != null)
            {
                FactureDTO.FromFactureEntity(existingFacture);
            }
            return new FactureDTO();
        }
        
        public async Task<FactureDTO?> GetFactureByReference(string reference)
        {
            Facture? existingFacture = await factureRepository.GetFactureByReference(reference);
            if (existingFacture != null)
            {
                return FactureDTO.FromFactureEntity(existingFacture);
            }
            else
            { 
                return null; 
            }            
        }



        public async Task<bool> UpdateFacture(int factureId, FactureUpdateDTO factureUpdateDTO)
        {
            Facture? existingFacture = await factureRepository.GetFactureById(factureId);

            if (existingFacture != null)
            {
                // Convertir FactureUpdateDTO en Facture
                Facture facture = factureUpdateDTO.ToFactureEntity();                

                // Récupérer les BonDeLivraison à partir des références
                var bonDeLivraisons = await bLService.GetBonDeLivraisonsByRefs(factureUpdateDTO.ListeRefsBLs);
                existingFacture.ListeBL = bonDeLivraisons;

                existingFacture.ReferenceFacture = existingFacture.ReferenceFacture;

                existingFacture.TitreClient = facture.TitreClient;
                existingFacture.NomClient = facture.NomClient;
                existingFacture.AdresseClient = facture.AdresseClient;
                existingFacture.MFClient = facture.MFClient;
                existingFacture.GSMClient = facture.GSMClient;

                
                existingFacture.TVA = facture.TVA;
                existingFacture.Remise = facture.Remise;

                existingFacture.MontantHTFacture = this.CalculerMontantTotalHT(facture);
                existingFacture.MontantTTCFacture = this.CalculerMontantTotalTTC(facture);

                await factureRepository.UpdateFacture(existingFacture);
                return true;
            }
            else
            {
                // Gérer le cas où la facture n'existe pas ici.
                //MessageBox.Show("Facture inexistante avec l'id: " + factureId);
                return false;
            }
        }





        public async Task<bool> DeleteFacture(int id)
        {
            return await factureRepository.DeleteFacture(id);
        }
        


        public decimal CalculerMontantTotalTTC(Facture facture)
        {
            if (facture != null)
            {
                decimal AmountTotal_TTC = 0;

                List<BonDeLivraison> ListeBLs = facture.ListeBL;

                if (ListeBLs != null)
                {
                    var BLsAmountsTTCList = ListeBLs.Select(t => t.MontantTotalTTCBL).ToList();

                    foreach (var amountTTC in BLsAmountsTTCList)
                    {
                        AmountTotal_TTC = AmountTotal_TTC + amountTTC;
                    }
                    AmountTotal_TTC = AmountTotal_TTC - ((AmountTotal_TTC * facture.Remise) / 100) + 1;

                    return AmountTotal_TTC; // Retourne le montant total TTC calculé
                }
                else
                {
                    //MessageBox.Show("liste bl vide.");
                    return 0; // Aucune BL, retourne zéro
                }
            }
            //MessageBox.Show("facture vide.");
            return 0; // Facture nulle, retourne zéro
        }

        public decimal CalculerMontantTotalHT(Facture facture)
        {
            if (facture != null)
            {
                decimal AmountTotal_HT = 0;

                List<BonDeLivraison> ListeBLs = facture.ListeBL;

                if (ListeBLs != null)
                {
                    var BLsAmountsHTList = ListeBLs.Select(t => (t.MontantTotalHTBL)).ToList();

                    foreach (decimal BLAmountHT in BLsAmountsHTList)
                    {
                        AmountTotal_HT = AmountTotal_HT + BLAmountHT;
                    }

                    return AmountTotal_HT; // Retourne le montant total HT calculé
                }
                else
                {
                    return 0; // Aucune BL, retourne zéro
                }
            }

            return 0; // Facture nulle, retourne zéro
        }
    }
}
